package com.pocketdeck.app.ui.components

import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.automirrored.rounded.Chat
import androidx.compose.material.icons.automirrored.rounded.VolumeDown
import androidx.compose.material.icons.automirrored.rounded.VolumeOff
import androidx.compose.material.icons.automirrored.rounded.VolumeUp
import androidx.compose.material.icons.rounded.Bolt
import androidx.compose.material.icons.rounded.Code
import androidx.compose.material.icons.rounded.Computer
import androidx.compose.material.icons.rounded.Folder
import androidx.compose.material.icons.rounded.Headset
import androidx.compose.material.icons.rounded.History
import androidx.compose.material.icons.rounded.Keyboard
import androidx.compose.material.icons.rounded.Layers
import androidx.compose.material.icons.rounded.Lightbulb
import androidx.compose.material.icons.rounded.Mic
import androidx.compose.material.icons.rounded.MicOff
import androidx.compose.material.icons.rounded.MonitorHeart
import androidx.compose.material.icons.rounded.Movie
import androidx.compose.material.icons.rounded.MusicNote
import androidx.compose.material.icons.rounded.PhotoCamera
import androidx.compose.material.icons.rounded.PlayArrow
import androidx.compose.material.icons.rounded.PowerSettingsNew
import androidx.compose.material.icons.rounded.Public
import androidx.compose.material.icons.rounded.RadioButtonChecked
import androidx.compose.material.icons.rounded.RocketLaunch
import androidx.compose.material.icons.rounded.Sensors
import androidx.compose.material.icons.rounded.SkipNext
import androidx.compose.material.icons.rounded.SkipPrevious
import androidx.compose.material.icons.rounded.SportsEsports
import androidx.compose.material.icons.rounded.Star
import androidx.compose.material.icons.rounded.Stop
import androidx.compose.material.icons.rounded.Terminal
import androidx.compose.material.icons.rounded.Tune
import androidx.compose.material.icons.rounded.Videocam
import androidx.compose.material.icons.rounded.Webhook
import androidx.compose.ui.graphics.vector.ImageVector

object IconRegistry {
    fun resolve(key: String?): ImageVector = when (key?.lowercase()?.trim()) {
        "play_pause" -> Icons.Rounded.PlayArrow
        "skip_previous" -> Icons.Rounded.SkipPrevious
        "skip_next" -> Icons.Rounded.SkipNext
        "stop" -> Icons.Rounded.Stop
        "volume_up" -> Icons.AutoMirrored.Rounded.VolumeUp
        "volume_down" -> Icons.AutoMirrored.Rounded.VolumeDown
        "volume_off" -> Icons.AutoMirrored.Rounded.VolumeOff
        "mic" -> Icons.Rounded.Mic
        "mic_off" -> Icons.Rounded.MicOff
        "headset" -> Icons.Rounded.Headset
        "music_note" -> Icons.Rounded.MusicNote
        "tune" -> Icons.Rounded.Tune
        "videocam" -> Icons.Rounded.Videocam
        "radio_button_checked" -> Icons.Rounded.RadioButtonChecked
        "sensors" -> Icons.Rounded.Sensors
        "history" -> Icons.Rounded.History
        "movie" -> Icons.Rounded.Movie
        "layers" -> Icons.Rounded.Layers
        "terminal" -> Icons.Rounded.Terminal
        "code" -> Icons.Rounded.Code
        "bolt" -> Icons.Rounded.Bolt
        "keyboard" -> Icons.Rounded.Keyboard
        "screenshot" -> Icons.Rounded.PhotoCamera
        "rocket" -> Icons.Rounded.RocketLaunch
        "globe" -> Icons.Rounded.Public
        "webhook" -> Icons.Rounded.Webhook
        "folder" -> Icons.Rounded.Folder
        "arrow_back" -> Icons.AutoMirrored.Rounded.ArrowBack
        "desktop" -> Icons.Rounded.Computer
        "monitor_heart" -> Icons.Rounded.MonitorHeart
        "lightbulb" -> Icons.Rounded.Lightbulb
        "star" -> Icons.Rounded.Star
        "gamepad" -> Icons.Rounded.SportsEsports
        "power" -> Icons.Rounded.PowerSettingsNew
        "chat" -> Icons.AutoMirrored.Rounded.Chat
        else -> Icons.Rounded.Bolt
    }
}
