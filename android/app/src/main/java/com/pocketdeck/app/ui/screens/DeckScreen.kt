package com.pocketdeck.app.ui.screens

import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.Brightness4
import androidx.compose.material.icons.rounded.BrightnessHigh
import androidx.compose.material.icons.rounded.Refresh
import androidx.compose.material.icons.rounded.Settings
import androidx.compose.material.icons.rounded.Videocam
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.pocketdeck.app.model.ConnectionStatus
import com.pocketdeck.app.model.DeckButton
import com.pocketdeck.app.ui.DeckUiState
import com.pocketdeck.app.ui.components.DeckKeyButton
import com.pocketdeck.app.ui.theme.DeckColors
import kotlinx.coroutines.delay

@Composable
fun DeckScreen(
    state: DeckUiState,
    onButtonPress: (DeckButton) -> Unit,
    onNavigateBack: () -> Unit,
    onSelectPage: (String) -> Unit,
    onToggleDim: () -> Unit,
    onReconnect: () -> Unit,
    onOpenSettings: () -> Unit
) {
    var toastMessage by remember { mutableStateOf<Pair<String, Boolean>?>(null) }

    LaunchedEffect(state.lastFeedback?.timestamp) {
        val fb = state.lastFeedback
        if (fb != null && !fb.success && fb.message.isNotBlank()) {
            toastMessage = fb.message to false
            delay(2600)
            toastMessage = null
        }
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(DeckColors.ChassisBg)
            .padding(10.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxSize(),
            horizontalArrangement = Arrangement.spacedBy(10.dp)
        ) {
            // Left Slim Hardware Control Rail
            HardwareControlRail(
                state = state,
                onNavigateBack = onNavigateBack,
                onToggleDim = onToggleDim,
                onReconnect = onReconnect,
                onOpenSettings = onOpenSettings
            )

            // Main Hardware Deck Bezel
            Column(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxHeight()
                    .clip(RoundedCornerShape(22.dp))
                    .background(
                        Brush.verticalGradient(
                            colors = listOf(Color(0xFF151923), Color(0xFF0D1017))
                        )
                    )
                    .border(1.dp, DeckColors.BorderSubtle, RoundedCornerShape(22.dp))
                    .padding(horizontal = 14.dp, vertical = 10.dp)
            ) {
                // Slim Page / Folder Header inside bezel
                DeckBezelHeader(
                    state = state,
                    onSelectPage = onSelectPage
                )

                Spacer(modifier = Modifier.height(8.dp))

                val profile = state.activeProfile
                val page = state.activePage

                if (profile == null || page == null) {
                    Box(
                        modifier = Modifier.fillMaxSize(),
                        contentAlignment = Alignment.Center
                    ) {
                        Column(horizontalAlignment = Alignment.CenterHorizontally) {
                            CircularProgressIndicator(
                                color = DeckColors.AccentBlue,
                                modifier = Modifier.size(30.dp),
                                strokeWidth = 2.5.dp
                            )
                            Spacer(modifier = Modifier.height(12.dp))
                            Text(
                                text = when (state.connectionStatus) {
                                    ConnectionStatus.AUTH_FAILED -> state.lastError ?: "Authentication failed"
                                    ConnectionStatus.RECONNECTING -> "Reconnecting to ${state.savedHost?.name ?: "PC"}..."
                                    else -> "Syncing deck from ${state.savedHost?.name ?: "PC"}..."
                                },
                                color = DeckColors.TextSecondary,
                                fontSize = 13.sp
                            )
                        }
                    }
                } else {
                    val cols = profile.columns.coerceIn(2, 8)
                    val rows = profile.rows.coerceIn(1, 5)
                    val buttonsBySlot = remember(page.buttons) {
                        page.buttons.associateBy { it.slot }
                    }

                    Column(
                        modifier = Modifier.fillMaxSize(),
                        verticalArrangement = Arrangement.spacedBy(10.dp)
                    ) {
                        for (r in 0 until rows) {
                            Row(
                                modifier = Modifier
                                    .weight(1f)
                                    .fillMaxWidth(),
                                horizontalArrangement = Arrangement.spacedBy(10.dp)
                            ) {
                                for (c in 0 until cols) {
                                    val slot = r * cols + c
                                    key(slot) {
                                        val btn = buttonsBySlot[slot]
                                        val keyFeedback = if (btn != null && state.lastFeedback?.buttonId == btn.id) {
                                            state.lastFeedback
                                        } else null
                                        DeckKeyButton(
                                            button = btn,
                                            liveState = btn?.let { state.liveStates[it.id] },
                                            savedHost = state.savedHost,
                                            feedback = keyFeedback,
                                            hapticsEnabled = state.hapticsEnabled,
                                            dimMode = state.dimMode,
                                            onPress = onButtonPress,
                                            modifier = Modifier
                                                .weight(1f)
                                                .fillMaxHeight()
                                        )
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        // Error / Status Banner
        AnimatedVisibility(
            visible = toastMessage != null || state.connectionStatus == ConnectionStatus.AUTH_FAILED,
            enter = fadeIn(),
            exit = fadeOut(),
            modifier = Modifier
                .align(Alignment.BottomCenter)
                .padding(bottom = 14.dp)
        ) {
            val text = toastMessage?.first ?: state.lastError ?: "Connection error"
            Box(
                modifier = Modifier
                    .clip(RoundedCornerShape(999.dp))
                    .background(Color(0xEE2B161A))
                    .border(1.dp, DeckColors.ErrorRed.copy(alpha = 0.6f), RoundedCornerShape(999.dp))
                    .padding(horizontal = 16.dp, vertical = 7.dp)
            ) {
                Text(
                    text = text,
                    color = Color(0xFFFECACA),
                    fontSize = 12.sp,
                    fontWeight = FontWeight.Medium
                )
            }
        }
    }
}

@Composable
private fun HardwareControlRail(
    state: DeckUiState,
    onNavigateBack: () -> Unit,
    onToggleDim: () -> Unit,
    onReconnect: () -> Unit,
    onOpenSettings: () -> Unit
) {
    val dotColor = when (state.connectionStatus) {
        ConnectionStatus.CONNECTED -> DeckColors.OnlineGreen
        ConnectionStatus.CONNECTING, ConnectionStatus.RECONNECTING -> DeckColors.WarnAmber
        ConnectionStatus.DISCONNECTED, ConnectionStatus.AUTH_FAILED -> DeckColors.ErrorRed
    }

    Column(
        modifier = Modifier
            .width(50.dp)
            .fillMaxHeight()
            .clip(RoundedCornerShape(18.dp))
            .background(DeckColors.RailBg)
            .border(1.dp, DeckColors.BorderSubtle, RoundedCornerShape(18.dp))
            .padding(vertical = 10.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.SpaceBetween
    ) {
        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            // Connection status LED
            Box(
                modifier = Modifier
                    .size(32.dp)
                    .clip(CircleShape)
                    .background(dotColor.copy(alpha = 0.14f))
                    .clickable { onOpenSettings() },
                contentAlignment = Alignment.Center
            ) {
                Box(
                    modifier = Modifier
                        .size(10.dp)
                        .clip(CircleShape)
                        .background(dotColor)
                )
            }

            // OBS indicator dot
            Box(
                modifier = Modifier
                    .size(30.dp)
                    .clip(RoundedCornerShape(10.dp))
                    .background(
                        if (state.obsConnected) Color(0x228B5CF6) else Color(0x0DFFFFFF)
                    ),
                contentAlignment = Alignment.Center
            ) {
                Icon(
                    imageVector = Icons.Rounded.Videocam,
                    contentDescription = "OBS Status",
                    tint = if (state.obsConnected) Color(0xFFA78BFA) else DeckColors.TextMuted,
                    modifier = Modifier.size(16.dp)
                )
            }

            if (state.canGoBack) {
                IconButton(
                    onClick = onNavigateBack,
                    modifier = Modifier.size(36.dp)
                ) {
                    Icon(
                        imageVector = Icons.AutoMirrored.Rounded.ArrowBack,
                        contentDescription = "Back",
                        tint = DeckColors.TextPrimary,
                        modifier = Modifier.size(20.dp)
                    )
                }
            }
        }

        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(4.dp)
        ) {
            if (state.connectionStatus != ConnectionStatus.CONNECTED) {
                IconButton(
                    onClick = onReconnect,
                    modifier = Modifier.size(36.dp)
                ) {
                    Icon(
                        imageVector = Icons.Rounded.Refresh,
                        contentDescription = "Reconnect",
                        tint = DeckColors.WarnAmber,
                        modifier = Modifier.size(19.dp)
                    )
                }
            }

            IconButton(
                onClick = onToggleDim,
                modifier = Modifier.size(36.dp)
            ) {
                Icon(
                    imageVector = if (state.dimMode) Icons.Rounded.Brightness4 else Icons.Rounded.BrightnessHigh,
                    contentDescription = "Dim Mode",
                    tint = if (state.dimMode) DeckColors.AccentBlue else DeckColors.TextSecondary,
                    modifier = Modifier.size(19.dp)
                )
            }

            IconButton(
                onClick = onOpenSettings,
                modifier = Modifier.size(36.dp)
            ) {
                Icon(
                    imageVector = Icons.Rounded.Settings,
                    contentDescription = "Settings",
                    tint = DeckColors.TextSecondary,
                    modifier = Modifier.size(19.dp)
                )
            }
        }
    }
}

@Composable
private fun DeckBezelHeader(
    state: DeckUiState,
    onSelectPage: (String) -> Unit
) {
    val pages = state.activeProfile?.pages.orEmpty()
    val activePageId = state.activePage?.id

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .height(26.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.SpaceBetween
    ) {
        Row(
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(6.dp)
        ) {
            for (pg in pages) {
                val isSelected = pg.id == activePageId
                Box(
                    modifier = Modifier
                        .clip(RoundedCornerShape(999.dp))
                        .background(
                            if (isSelected) DeckColors.AccentBlue.copy(alpha = 0.22f)
                            else Color(0x0AFFFFFF)
                        )
                        .border(
                            width = 1.dp,
                            color = if (isSelected) DeckColors.AccentBlue.copy(alpha = 0.65f) else Color.Transparent,
                            shape = RoundedCornerShape(999.dp)
                        )
                        .clickable { onSelectPage(pg.id) }
                        .padding(horizontal = 10.dp, vertical = 3.dp)
                ) {
                    Text(
                        text = pg.name,
                        color = if (isSelected) Color.White else DeckColors.TextSecondary,
                        fontSize = 11.sp,
                        fontWeight = if (isSelected) FontWeight.SemiBold else FontWeight.Normal,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            }
        }

        Text(
            text = state.savedHost?.name ?: "PocketDeck",
            color = DeckColors.TextMuted,
            fontSize = 11.sp,
            fontWeight = FontWeight.Medium,
            maxLines = 1
        )
    }
}
