package com.pocketdeck.app.ui.theme

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color

object DeckColors {
    val ChassisBg = Color(0xFF0A0D13)
    val BezelBg = Color(0xFF121620)
    val RailBg = Color(0xFF10141D)
    val KeyDefault = Color(0xFF1C2028)
    val EmptySlot = Color(0xFF10141B)
    val AccentBlue = Color(0xFF3B82F6)
    val OnlineGreen = Color(0xFF22C55E)
    val WarnAmber = Color(0xFFF59E0B)
    val ErrorRed = Color(0xFFEF4444)
    val TextPrimary = Color(0xFFF1F5F9)
    val TextSecondary = Color(0xFF94A3B8)
    val TextMuted = Color(0xFF64748B)
    val BorderSubtle = Color(0x18FFFFFF)
    val BorderStrong = Color(0x30FFFFFF)
}

private val PocketDeckColorScheme = darkColorScheme(
    primary = DeckColors.AccentBlue,
    onPrimary = Color.White,
    background = DeckColors.ChassisBg,
    onBackground = DeckColors.TextPrimary,
    surface = DeckColors.BezelBg,
    onSurface = DeckColors.TextPrimary,
    surfaceVariant = DeckColors.KeyDefault,
    onSurfaceVariant = DeckColors.TextSecondary,
    error = DeckColors.ErrorRed,
    onError = Color.White
)

@Composable
fun PocketDeckTheme(content: @Composable () -> Unit) {
    MaterialTheme(
        colorScheme = PocketDeckColorScheme,
        content = content
    )
}

fun parseHexColor(hex: String?, fallback: Color): Color {
    if (hex.isNullOrBlank()) return fallback
    return try {
        val clean = hex.trim().removePrefix("#")
        val colorInt = when (clean.length) {
            6 -> (0xFF000000 or clean.toLong(16)).toInt()
            8 -> clean.toLong(16).toInt()
            else -> return fallback
        }
        Color(colorInt)
    } catch (_: Exception) {
        fallback
    }
}

fun Color.lighten(amount: Float = 0.08f): Color {
    return Color(
        red = (red + amount).coerceIn(0f, 1f),
        green = (green + amount).coerceIn(0f, 1f),
        blue = (blue + amount).coerceIn(0f, 1f),
        alpha = alpha
    )
}

fun Color.darken(amount: Float = 0.08f): Color {
    return Color(
        red = (red - amount).coerceIn(0f, 1f),
        green = (green - amount).coerceIn(0f, 1f),
        blue = (blue - amount).coerceIn(0f, 1f),
        alpha = alpha
    )
}
