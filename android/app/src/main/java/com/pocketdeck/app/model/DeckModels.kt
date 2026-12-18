package com.pocketdeck.app.model

import kotlinx.serialization.Serializable

@Serializable
data class PairingPayload(
    val v: Int = 1,
    val name: String = "Windows PC",
    val host: String,
    val port: Int = 5178,
    val token: String
)

@Serializable
data class DeckConfig(
    val version: Int = 1,
    val deviceName: String = "",
    val activeProfileId: String = "main",
    val profiles: List<DeckProfile> = emptyList()
)

@Serializable
data class DeckProfile(
    val id: String,
    val name: String,
    val columns: Int = 5,
    val rows: Int = 3,
    val pages: List<DeckPage> = emptyList()
)

@Serializable
data class DeckPage(
    val id: String,
    val name: String,
    val isFolder: Boolean = false,
    val linkedObsScene: String? = null,
    val buttons: List<DeckButton> = emptyList()
)

@Serializable
data class DeckButton(
    val id: String,
    val slot: Int,
    val label: String = "",
    val sublabel: String = "",
    val icon: String = "bolt",
    val iconUrl: String? = null,
    val backgroundColor: String = "#1C2028",
    val accentColor: String = "#3B82F6",
    val action: ActionConfig = ActionConfig()
)

@Serializable
data class ActionConfig(
    val type: String = "none",
    val params: Map<String, String> = emptyMap()
)

@Serializable
data class ButtonLiveState(
    val active: Boolean = false,
    val muted: Boolean = false,
    val badge: String? = null,
    val progress: Float? = null,
    val glowColor: String? = null,
    val label: String? = null,
    val sublabel: String? = null
)

@Serializable
data class ServerWsEnvelope(
    val type: String = "",
    val deck: DeckConfig? = null,
    val states: Map<String, ButtonLiveState>? = null,
    val obsConnected: Boolean? = null,
    val buttonId: String? = null,
    val profileId: String? = null,
    val pageId: String? = null,
    val reason: String? = null,
    val success: Boolean? = null,
    val message: String? = null,
    val ts: Long? = null
)

data class PageNavigationEvent(
    val profileId: String?,
    val pageId: String,
    val timestamp: Long = System.currentTimeMillis()
)

@Serializable
data class ClientKeyPressMsg(
    val type: String = "key_press",
    val buttonId: String,
    val profileId: String,
    val pageId: String
)

@Serializable
data class ClientSimpleMsg(
    val type: String,
    val ts: Long? = null
)

data class SavedHost(
    val name: String,
    val host: String,
    val port: Int,
    val token: String
) {
    val baseHttpUrl: String get() = "http://$host:$port"
    fun iconFullUrl(relativeOrAbsolute: String): String {
        val base = if (relativeOrAbsolute.startsWith("http")) relativeOrAbsolute else "$baseHttpUrl$relativeOrAbsolute"
        val sep = if (base.contains("?")) "&" else "?"
        return "$base${sep}token=$token"
    }
}

enum class ConnectionStatus {
    DISCONNECTED,
    CONNECTING,
    CONNECTED,
    RECONNECTING,
    AUTH_FAILED
}

data class ActionFeedback(
    val buttonId: String,
    val success: Boolean,
    val message: String,
    val timestamp: Long = System.currentTimeMillis()
)
