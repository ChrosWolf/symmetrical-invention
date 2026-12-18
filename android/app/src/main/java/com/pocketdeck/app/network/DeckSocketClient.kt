package com.pocketdeck.app.network

import android.os.Build
import com.pocketdeck.app.model.ActionFeedback
import com.pocketdeck.app.model.ButtonLiveState
import com.pocketdeck.app.model.ClientKeyPressMsg
import com.pocketdeck.app.model.ClientSimpleMsg
import com.pocketdeck.app.model.ConnectionStatus
import com.pocketdeck.app.model.DeckConfig
import com.pocketdeck.app.model.PageNavigationEvent
import com.pocketdeck.app.model.SavedHost
import com.pocketdeck.app.model.ServerWsEnvelope
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.cancel
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import kotlinx.serialization.encodeToString
import kotlinx.serialization.json.Json
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.Response
import okhttp3.WebSocket
import okhttp3.WebSocketListener
import java.net.URLEncoder
import java.util.concurrent.TimeUnit

class DeckSocketClient(
    private val onDeckJsonReceived: (String) -> Unit
) {
    private val json = Json {
        ignoreUnknownKeys = true
        isLenient = true
        encodeDefaults = true
    }

    private val okHttp = OkHttpClient.Builder()
        .connectTimeout(5, TimeUnit.SECONDS)
        .readTimeout(0, TimeUnit.MILLISECONDS)
        .pingInterval(20, TimeUnit.SECONDS)
        .build()

    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)

    private var activeHost: SavedHost? = null
    private var webSocket: WebSocket? = null
    private var reconnectJob: Job? = null
    private var pingJob: Job? = null
    private var manualDisconnect = false
    private var reconnectAttempt = 0

    private val _status = MutableStateFlow(ConnectionStatus.DISCONNECTED)
    val status: StateFlow<ConnectionStatus> = _status.asStateFlow()

    private val _deck = MutableStateFlow<DeckConfig?>(null)
    val deck: StateFlow<DeckConfig?> = _deck.asStateFlow()

    private val _liveStates = MutableStateFlow<Map<String, ButtonLiveState>>(emptyMap())
    val liveStates: StateFlow<Map<String, ButtonLiveState>> = _liveStates.asStateFlow()

    private val _obsConnected = MutableStateFlow(false)
    val obsConnected: StateFlow<Boolean> = _obsConnected.asStateFlow()

    private val _lastError = MutableStateFlow<String?>(null)
    val lastError: StateFlow<String?> = _lastError.asStateFlow()

    private val _actionFeedback = MutableStateFlow<ActionFeedback?>(null)
    val actionFeedback: StateFlow<ActionFeedback?> = _actionFeedback.asStateFlow()

    private val _navigationEvent = MutableStateFlow<PageNavigationEvent?>(null)
    val navigationEvent: StateFlow<PageNavigationEvent?> = _navigationEvent.asStateFlow()

    fun loadCachedDeck(deckJson: String) {
        if (_deck.value != null) return
        runCatching {
            val parsed = json.decodeFromString<DeckConfig>(deckJson)
            _deck.value = parsed
        }
    }

    fun connect(host: SavedHost) {
        manualDisconnect = false
        activeHost = host
        reconnectAttempt = 0
        reconnectJob?.cancel()
        openSocket(host, isRetry = false)
    }

    fun reconnectNow() {
        val host = activeHost ?: return
        manualDisconnect = false
        reconnectAttempt = 0
        reconnectJob?.cancel()
        openSocket(host, isRetry = false)
    }

    fun disconnect() {
        manualDisconnect = true
        activeHost = null
        reconnectJob?.cancel()
        pingJob?.cancel()
        webSocket?.close(1000, "User disconnected")
        webSocket = null
        _status.value = ConnectionStatus.DISCONNECTED
        _lastError.value = null
    }

    fun destroy() {
        disconnect()
        scope.cancel()
        okHttp.dispatcher.executorService.shutdown()
    }

    fun sendKeyPress(buttonId: String, profileId: String, pageId: String): Boolean {
        val ws = webSocket ?: return false
        val payload = json.encodeToString(
            ClientKeyPressMsg(
                buttonId = buttonId,
                profileId = profileId,
                pageId = pageId
            )
        )
        return ws.send(payload)
    }

    fun requestSync() {
        val ws = webSocket ?: return
        ws.send(json.encodeToString(ClientSimpleMsg(type = "request_sync")))
    }

    private fun openSocket(host: SavedHost, isRetry: Boolean) {
        pingJob?.cancel()
        webSocket?.cancel()
        webSocket = null

        _status.value = if (isRetry) ConnectionStatus.RECONNECTING else ConnectionStatus.CONNECTING
        _lastError.value = null

        val deviceName = URLEncoder.encode("${Build.MANUFACTURER} ${Build.MODEL}".trim(), "UTF-8")
        val url = "ws://${host.host}:${host.port}/ws?token=${host.token}&client=android&device=$deviceName"

        val request = Request.Builder().url(url).build()
        webSocket = okHttp.newWebSocket(request, object : WebSocketListener() {
            override fun onOpen(ws: WebSocket, response: Response) {
                reconnectAttempt = 0
                _status.value = ConnectionStatus.CONNECTED
                _lastError.value = null
                startHeartbeat(ws)
            }

            override fun onMessage(ws: WebSocket, text: String) {
                handleServerMessage(text)
            }

            override fun onClosing(ws: WebSocket, code: Int, reason: String) {
                ws.close(1000, null)
            }

            override fun onClosed(ws: WebSocket, code: Int, reason: String) {
                pingJob?.cancel()
                if (!manualDisconnect) {
                    scheduleReconnect("Connection closed")
                }
            }

            override fun onFailure(ws: WebSocket, t: Throwable, response: Response?) {
                pingJob?.cancel()
                if (manualDisconnect) return

                if (response?.code == 401) {
                    _status.value = ConnectionStatus.AUTH_FAILED
                    _lastError.value = "Invalid pairing token — re-scan QR code on PC"
                    return
                }

                scheduleReconnect(t.message ?: "Unable to reach PC")
            }
        })
    }

    private fun startHeartbeat(ws: WebSocket) {
        pingJob?.cancel()
        pingJob = scope.launch {
            while (isActive) {
                delay(20_000)
                runCatching {
                    ws.send(json.encodeToString(ClientSimpleMsg(type = "ping", ts = System.currentTimeMillis())))
                }
            }
        }
    }

    private fun scheduleReconnect(reason: String) {
        val host = activeHost ?: return
        _lastError.value = reason
        _status.value = ConnectionStatus.RECONNECTING

        reconnectJob?.cancel()
        reconnectJob = scope.launch {
            val backoffMs = minOf(6_000L, 1_000L * (1L shl minOf(reconnectAttempt, 3)))
            reconnectAttempt++
            delay(backoffMs)
            if (!manualDisconnect && activeHost == host) {
                openSocket(host, isRetry = true)
            }
        }
    }

    private fun handleServerMessage(text: String) {
        runCatching {
            val env = json.decodeFromString<ServerWsEnvelope>(text)
            when (env.type) {
                "deck_sync" -> {
                    env.deck?.let { newDeck ->
                        _deck.value = newDeck
                        onDeckJsonReceived(json.encodeToString(newDeck))
                    }
                    env.states?.let { _liveStates.value = it }
                    env.obsConnected?.let { _obsConnected.value = it }
                }
                "states_update" -> {
                    env.states?.let { _liveStates.value = it }
                    env.obsConnected?.let { _obsConnected.value = it }
                }
                "action_result" -> {
                    if (env.buttonId != null) {
                        _actionFeedback.value = ActionFeedback(
                            buttonId = env.buttonId,
                            success = env.success ?: true,
                            message = env.message ?: ""
                        )
                    }
                }
                "navigate_page" -> {
                    val targetPageId = env.pageId
                    if (!targetPageId.isNullOrBlank()) {
                        _navigationEvent.value = PageNavigationEvent(
                            profileId = env.profileId,
                            pageId = targetPageId
                        )
                    }
                }
            }
        }
    }
}
