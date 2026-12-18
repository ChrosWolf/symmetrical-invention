package com.pocketdeck.app.data

import android.content.Context
import androidx.datastore.core.DataStore
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.booleanPreferencesKey
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.intPreferencesKey
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import com.pocketdeck.app.model.SavedHost
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map

private val Context.dataStore: DataStore<Preferences> by preferencesDataStore(name = "pocketdeck_prefs")

data class AppPrefs(
    val savedHost: SavedHost? = null,
    val keepScreenOn: Boolean = true,
    val hapticsEnabled: Boolean = true,
    val dimMode: Boolean = false,
    val cachedDeckJson: String? = null
)

class HostPreferences(private val context: Context) {

    private object Keys {
        val HOST = stringPreferencesKey("host")
        val PORT = intPreferencesKey("port")
        val TOKEN = stringPreferencesKey("token")
        val PC_NAME = stringPreferencesKey("pc_name")
        val KEEP_SCREEN_ON = booleanPreferencesKey("keep_screen_on")
        val HAPTICS_ENABLED = booleanPreferencesKey("haptics_enabled")
        val DIM_MODE = booleanPreferencesKey("dim_mode")
        val CACHED_DECK = stringPreferencesKey("cached_deck_json")
    }

    val prefsFlow: Flow<AppPrefs> = context.dataStore.data.map { prefs ->
        val host = prefs[Keys.HOST]
        val token = prefs[Keys.TOKEN]
        val savedHost = if (!host.isNullOrBlank() && !token.isNullOrBlank()) {
            SavedHost(
                name = prefs[Keys.PC_NAME] ?: "Windows PC",
                host = host,
                port = prefs[Keys.PORT] ?: 5178,
                token = token
            )
        } else null

        AppPrefs(
            savedHost = savedHost,
            keepScreenOn = prefs[Keys.KEEP_SCREEN_ON] ?: true,
            hapticsEnabled = prefs[Keys.HAPTICS_ENABLED] ?: true,
            dimMode = prefs[Keys.DIM_MODE] ?: false,
            cachedDeckJson = prefs[Keys.CACHED_DECK]
        )
    }

    suspend fun saveHost(host: SavedHost) {
        context.dataStore.edit { prefs ->
            prefs[Keys.HOST] = host.host
            prefs[Keys.PORT] = host.port
            prefs[Keys.TOKEN] = host.token
            prefs[Keys.PC_NAME] = host.name
        }
    }

    suspend fun clearHost() {
        context.dataStore.edit { prefs ->
            prefs.remove(Keys.HOST)
            prefs.remove(Keys.PORT)
            prefs.remove(Keys.TOKEN)
            prefs.remove(Keys.PC_NAME)
            prefs.remove(Keys.CACHED_DECK)
        }
    }

    suspend fun saveCachedDeck(json: String) {
        context.dataStore.edit { prefs ->
            prefs[Keys.CACHED_DECK] = json
        }
    }

    suspend fun setKeepScreenOn(enabled: Boolean) {
        context.dataStore.edit { it[Keys.KEEP_SCREEN_ON] = enabled }
    }

    suspend fun setHapticsEnabled(enabled: Boolean) {
        context.dataStore.edit { it[Keys.HAPTICS_ENABLED] = enabled }
    }

    suspend fun setDimMode(enabled: Boolean) {
        context.dataStore.edit { it[Keys.DIM_MODE] = enabled }
    }
}
