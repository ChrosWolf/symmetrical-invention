package com.pocketdeck.app.ui.components

import android.os.Build
import android.os.VibrationEffect
import android.os.Vibrator
import android.os.VibratorManager
import androidx.compose.animation.animateColorAsState
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.scale
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import coil.compose.AsyncImage
import com.pocketdeck.app.model.ActionFeedback
import com.pocketdeck.app.model.ButtonLiveState
import com.pocketdeck.app.model.DeckButton
import com.pocketdeck.app.model.SavedHost
import com.pocketdeck.app.ui.theme.DeckColors
import com.pocketdeck.app.ui.theme.darken
import com.pocketdeck.app.ui.theme.lighten
import com.pocketdeck.app.ui.theme.parseHexColor
import kotlinx.coroutines.delay

@Composable
fun DeckKeyButton(
    button: DeckButton?,
    liveState: ButtonLiveState?,
    savedHost: SavedHost?,
    feedback: ActionFeedback?,
    hapticsEnabled: Boolean,
    dimMode: Boolean,
    onPress: (DeckButton) -> Unit,
    modifier: Modifier = Modifier
) {
    val shape = RoundedCornerShape(16.dp)

    if (button == null) {
        Box(
            modifier = modifier
                .clip(shape)
                .background(DeckColors.EmptySlot.copy(alpha = if (dimMode) 0.45f else 0.75f))
                .border(1.dp, Color(0x0DFFFFFF), shape)
        )
        return
    }

    val context = LocalContext.current
    val vibrator = remember(context) { resolveVibrator(context) }
    var isPressed by remember { mutableStateOf(false) }
    var flashColor by remember { mutableStateOf<Color?>(null) }

    LaunchedEffect(feedback?.timestamp) {
        if (feedback != null && feedback.buttonId == button.id) {
            flashColor = if (feedback.success) DeckColors.OnlineGreen else DeckColors.ErrorRed
            delay(260)
            flashColor = null
        }
    }

    val baseBg = remember(button.backgroundColor) { parseHexColor(button.backgroundColor, DeckColors.KeyDefault) }
    val accentColor = remember(button.accentColor) { parseHexColor(button.accentColor, DeckColors.AccentBlue) }
    val liveGlow = remember(liveState?.glowColor, liveState?.active, accentColor) {
        liveState?.glowColor?.let { parseHexColor(it, accentColor) }
            ?: if (liveState?.active == true) accentColor else null
    }

    val targetBorderColor = when {
        flashColor != null -> flashColor!!
        liveGlow != null -> liveGlow
        isPressed -> accentColor.copy(alpha = 0.85f)
        else -> Color(0x1EFFFFFF)
    }

    val animatedBorder by animateColorAsState(
        targetValue = targetBorderColor,
        animationSpec = tween(140),
        label = "keyBorder"
    )
    val scale by animateFloatAsState(
        targetValue = if (isPressed) 0.93f else 1f,
        animationSpec = tween(85),
        label = "keyScale"
    )

    val topBevel = baseBg.lighten(if (dimMode) 0.03f else 0.09f)
    val bottomShade = baseBg.darken(0.05f)
    val contentAlpha = if (dimMode) 0.65f else 1f

    Box(
        modifier = modifier
            .scale(scale)
            .shadow(
                elevation = if (isPressed) 2.dp else if (liveGlow != null) 10.dp else 6.dp,
                shape = shape,
                ambientColor = liveGlow ?: Color.Black,
                spotColor = liveGlow ?: Color.Black
            )
            .clip(shape)
            .background(
                Brush.verticalGradient(
                    colors = listOf(
                        topBevel.copy(alpha = if (dimMode) 0.72f else 1f),
                        bottomShade.copy(alpha = if (dimMode) 0.85f else 1f)
                    )
                )
            )
            .border(
                width = if (liveGlow != null || flashColor != null) 2.dp else 1.dp,
                color = animatedBorder,
                shape = shape
            )
            .pointerInput(button.id, hapticsEnabled) {
                detectTapGestures(
                    onPress = {
                        isPressed = true
                        if (hapticsEnabled) {
                            triggerClickHaptic(vibrator)
                        }
                        onPress(button)
                        tryAwaitRelease()
                        isPressed = false
                    }
                )
            }
            .padding(horizontal = 8.dp, vertical = 8.dp)
    ) {
        // Subtle live radial glow wash when active
        if (liveGlow != null) {
            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(
                        Brush.radialGradient(
                            colors = listOf(liveGlow.copy(alpha = 0.18f), Color.Transparent)
                        )
                    )
            )
        }

        // Main Icon + Label content
        Column(
            modifier = Modifier.fillMaxSize(),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center
        ) {
            val iconUrl = button.iconUrl
            if (!iconUrl.isNullOrBlank() && savedHost != null) {
                AsyncImage(
                    model = savedHost.iconFullUrl(iconUrl),
                    contentDescription = button.label,
                    contentScale = ContentScale.Fit,
                    modifier = Modifier
                        .size(34.dp)
                        .clip(RoundedCornerShape(8.dp))
                )
            } else {
                Icon(
                    imageVector = IconRegistry.resolve(button.icon),
                    contentDescription = button.label,
                    tint = (liveGlow ?: accentColor).copy(alpha = contentAlpha),
                    modifier = Modifier.size(30.dp)
                )
            }

            val displayLabel = liveState?.label?.takeIf { it.isNotBlank() } ?: button.label
            if (displayLabel.isNotBlank()) {
                Spacer(modifier = Modifier.height(6.dp))
                Text(
                    text = displayLabel,
                    color = DeckColors.TextPrimary.copy(alpha = contentAlpha),
                    fontSize = 12.sp,
                    fontWeight = FontWeight.SemiBold,
                    maxLines = 2,
                    overflow = TextOverflow.Ellipsis,
                    textAlign = TextAlign.Center,
                    lineHeight = 14.sp
                )
            }

            val displaySublabel = liveState?.sublabel ?: button.sublabel
            if (displaySublabel.isNotBlank()) {
                Text(
                    text = displaySublabel,
                    color = DeckColors.TextSecondary.copy(alpha = contentAlpha * 0.85f),
                    fontSize = 10.sp,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                    textAlign = TextAlign.Center
                )
            }
        }

        // Live status badge (top-right)
        val badge = liveState?.badge
        if (!badge.isNullOrBlank()) {
            val badgeBg = liveGlow?.copy(alpha = 0.88f) ?: Color(0xCC0F172A)
            Box(
                modifier = Modifier
                    .align(Alignment.TopEnd)
                    .clip(RoundedCornerShape(6.dp))
                    .background(badgeBg)
                    .border(0.75.dp, Color(0x28FFFFFF), RoundedCornerShape(6.dp))
                    .padding(horizontal = 5.dp, vertical = 1.5.dp)
            ) {
                Text(
                    text = badge,
                    color = Color.White.copy(alpha = contentAlpha),
                    fontSize = 9.sp,
                    fontWeight = FontWeight.Bold,
                    letterSpacing = 0.4.sp
                )
            }
        }

        // Volume / progress strip (bottom)
        val progress = liveState?.progress
        if (progress != null) {
            val clamped = progress.coerceIn(0f, 1f)
            Box(
                modifier = Modifier
                    .align(Alignment.BottomCenter)
                    .fillMaxWidth()
                    .padding(horizontal = 4.dp)
                    .height(3.dp)
                    .clip(RoundedCornerShape(2.dp))
                    .background(Color(0x22FFFFFF))
            ) {
                Box(
                    modifier = Modifier
                        .fillMaxHeight()
                        .fillMaxWidth(clamped)
                        .clip(RoundedCornerShape(2.dp))
                        .background(
                            if (liveState.muted) DeckColors.ErrorRed else accentColor
                        )
                )
            }
        }
    }
}

private fun resolveVibrator(context: android.content.Context): Vibrator? {
    return runCatching {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
            context.getSystemService(VibratorManager::class.java)?.defaultVibrator
        } else {
            @Suppress("DEPRECATION")
            context.getSystemService(Vibrator::class.java)
        }
    }.getOrNull()
}

private fun triggerClickHaptic(vibrator: Vibrator?) {
    if (vibrator == null) return
    runCatching {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            vibrator.vibrate(VibrationEffect.createPredefined(VibrationEffect.EFFECT_CLICK))
        } else {
            @Suppress("DEPRECATION")
            vibrator.vibrate(VibrationEffect.createOneShot(18, VibrationEffect.DEFAULT_AMPLITUDE))
        }
    }
}
