package com.pocketdeck.app.ui

import android.app.Application
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import com.pocketdeck.app.data.HostPreferences
import com.pocketdeck.app.model.ActionFeedback
import com.pocketdeck.app.model.ButtonLiveState
import com.pocketdeck.app.model.ConnectionStatus
import com.pocketdeck.app.model.DeckButton
import com.pocketdeck.app.model.DeckConfig
import com.pocketdeck.app.model.DeckPage
import com.pocketdeck.app.model.DeckProfile
import com.pocketdeck.app.model.PairingPayload
import com.pocketdeck.app.model.SavedHost
import com.pocketdeck.app.network.DeckSocketClient
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import kotlinx.serialization.json.Json

data class DeckUiState(
    val savedHost: SavedHost? = null,
    val connectionStatus: ConnectionStatus = ConnectionStatus.DISCONNECTED,
    val lastError: String? = null,
    val obsConnected: Boolean = false,
    val deck: DeckConfig? = null,
    val activeProfile: DeckProfile? = null,
    val activePage: DeckPage? = null,
    val canGoBack: Boolean = false,
    val liveStates: Map<String, ButtonLiveState> = emptyMap(),
    val lastFeedback: ActionFeedback? = null,
    val keepScreenOn: Boolean = true,
    val hapticsEnabled: Boolean = true,
    val dimMode: Boolean = false,
    val showPairingOverride: Boolean = false
)

class DeckViewModel(application: Application) : AndroidViewModel(application) {

    private val prefs = HostPreferences(application.applicationContext)
    private val qrJson = Json { ignoreUnknownKeys = true; isLenient = true }

    private val socketClient = DeckSocketClient(
        onDeckJsonReceived = { deckJson ->
            viewModelScope.launch { prefs.saveCachedDeck(deckJson) }
        }
    )

    private val _selectedProfileId = MutableStateFlow<String?>(null)
    private val _pageStack = MutableStateFlow<List<String>>(emptyList())
    private val _showPairingOverride = MutableStateFlow(false)
    private val _localToast = MutableStateFlow<ActionFeedback?>(null)

    private var lastConnectedHost: SavedHost? = null

    val uiState: StateFlow<DeckUiState> = combine(
        prefs.prefsFlow,
        socketClient.status,
        socketClient.deck,
        socketClient.liveStates,
        socketClient.obsConnected,
        socketClient.lastError,
        socketClient.actionFeedback,
        _selectedProfileId,
        _pageStack,
        _showPairingOverride,
        _localToast
    ) { values ->
        val appPrefs = values[0] as com.pocketdeck.app.data.AppPrefs
        val status = values[1] as ConnectionStatus
        val deck = values[2] as DeckConfig?
        @Suppress("UNCHECKED_CAST")
        val liveStates = values[3] as Map<String, ButtonLiveState>
        val obsConnected = values[4] as Boolean
        val lastError = values[5] as String?
        val remoteFeedback = values[6] as ActionFeedback?
        val selectedProfId = values[7] as String?
        @Suppress("UNCHECKED_CAST")
        val pageStack = values[8] as List<String>
        val showPairingOverride = values[9] as Boolean
        val localFeedback = values[10] as ActionFeedback?

        val profile = deck?.profiles?.find { it.id == selectedProfId }
            ?: deck?.profiles?.find { it.id == deck.activeProfileId }
            ?: deck?.profiles?.firstOrNull()

        val currentPageId = pageStack.lastOrNull()
        val page = profile?.pages?.find { it.id == currentPageId }
            ?: profile?.pages?.firstOrNull()

        val latestFeedback = listOfNotNull(remoteFeedback, localFeedback)
            .maxByOrNull { it.timestamp }

        DeckUiState(
            savedHost = appPrefs.savedHost,
            connectionStatus = status,
            lastError = lastError,
            obsConnected = obsConnected,
            deck = deck,
            activeProfile = profile,
            activePage = page,
            canGoBack = pageStack.size > 1,
            liveStates = liveStates,
            lastFeedback = latestFeedback,
            keepScreenOn = appPrefs.keepScreenOn,
            hapticsEnabled = appPrefs.hapticsEnabled,
            dimMode = appPrefs.dimMode,
            showPairingOverride = showPairingOverride
        )
    }.stateIn(viewModelScope, SharingStarted.Eagerly, DeckUiState())

    init {
        viewModelScope.launch {
            prefs.prefsFlow.collect { appPrefs ->
                appPrefs.cachedDeckJson?.let { socketClient.loadCachedDeck(it) }
                val host = appPrefs.savedHost
                if (host != null && host != lastConnectedHost) {
                    lastConnectedHost = host
                    socketClient.connect(host)
                }
            }
        }
        viewModelScope.launch {
            socketClient.navigationEvent.collect { nav ->
                if (nav != null) {
                    if (!nav.profileId.isNullOrBlank()) {
                        _selectedProfileId.value = nav.profileId
                    }
                    _pageStack.value = listOf(nav.pageId)
                }
            }
        }
    }

    fun pairFromQrContent(rawQr: String): Result<SavedHost> {
        return runCatching {
            val payload = qrJson.decodeFromString<PairingPayload>(rawQr.trim())
            require(payload.host.isNotBlank() && payload.token.isNotBlank()) { "QR payload missing host or token" }
            val host = SavedHost(
                name = payload.name.ifBlank { "Windows PC" },
                host = payload.host.trim(),
                port = payload.port,
                token = payload.token.trim()
            )
            connectAndSave(host)
            host
        }
    }

    fun connectManual(hostIp: String, portStr: String, token: String, pcName: String = "Windows PC"): Result<SavedHost> {
        return runCatching {
            val cleanHost = hostIp.trim()
            val port = portStr.trim().toIntOrNull() ?: 5178
            val cleanToken = token.trim()
            require(cleanHost.isNotBlank()) { "Enter your PC's LAN IP address" }
            require(port in 1..65535) { "Port must be between 1 and 65535" }
            require(cleanToken.isNotBlank()) { "Enter the pairing token shown on your PC" }
            val host = SavedHost(name = pcName.ifBlank { "Windows PC" }, host = cleanHost, port = port, token = cleanToken)
            connectAndSave(host)
            host
        }
    }

    private fun connectAndSave(host: SavedHost) {
        viewModelScope.launch {
            lastConnectedHost = host
            _showPairingOverride.value = false
            _pageStack.value = emptyList()
            prefs.saveHost(host)
            socketClient.connect(host)
        }
    }

    fun openPairingScreen() {
        _showPairingOverride.value = true
    }

    fun closePairingScreen() {
        _showPairingOverride.value = false
    }

    fun unpairHost() {
        viewModelScope.launch {
            lastConnectedHost = null
            socketClient.disconnect()
            prefs.clearHost()
            _pageStack.value = emptyList()
            _showPairingOverride.value = false
        }
    }

    fun reconnectNow() {
        socketClient.reconnectNow()
    }

    fun selectProfile(profileId: String) {
        _selectedProfileId.value = profileId
        _pageStack.value = emptyList()
    }

    fun navigateToPage(pageId: String, pushToStack: Boolean = false) {
        val current = uiState.value.activePage?.id
        if (pushToStack) {
            val base = if (_pageStack.value.isEmpty() && current != null) listOf(current) else _pageStack.value
            _pageStack.value = base + pageId
        } else {
            _pageStack.value = listOf(pageId)
        }
    }

    fun navigateBack() {
        val stack = _pageStack.value
        if (stack.size > 1) {
            _pageStack.value = stack.dropLast(1)
        } else {
            val homeId = uiState.value.activeProfile?.pages?.firstOrNull()?.id
            if (homeId != null) _pageStack.value = listOf(homeId)
        }
    }

    fun onButtonPressed(button: DeckButton) {
        val actionType = button.action.type.lowercase()
        when (actionType) {
            "folder" -> {
                val targetPageId = button.action.params["pageId"]
                if (!targetPageId.isNullOrBlank()) {
                    navigateToPage(targetPageId, pushToStack = true)
                }
                return
            }
            "back" -> {
                navigateBack()
                return
            }
            "none", "" -> return
        }

        val profileId = uiState.value.activeProfile?.id ?: return
        val pageId = uiState.value.activePage?.id ?: return

        val sent = socketClient.sendKeyPress(button.id, profileId, pageId)
        if (!sent) {
            _localToast.value = ActionFeedback(
                buttonId = button.id,
                success = false,
                message = "Not connected to PC"
            )
        }
    }

    fun setKeepScreenOn(enabled: Boolean) {
        viewModelScope.launch { prefs.setKeepScreenOn(enabled) }
    }

    fun setHapticsEnabled(enabled: Boolean) {
        viewModelScope.launch { prefs.setHapticsEnabled(enabled) }
    }

    fun setDimMode(enabled: Boolean) {
        viewModelScope.launch { prefs.setDimMode(enabled) }
    }

    override fun onCleared() {
        socketClient.destroy()
        super.onCleared()
    }
}
