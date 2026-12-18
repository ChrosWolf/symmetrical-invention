package com.pocketdeck.app.ui.screens

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Switch
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.window.Dialog
import androidx.compose.ui.window.DialogProperties
import com.pocketdeck.app.model.ConnectionStatus
import com.pocketdeck.app.ui.DeckUiState
import com.pocketdeck.app.ui.theme.DeckColors

@Composable
fun SettingsDialog(
    state: DeckUiState,
    onDismiss: () -> Unit,
    onSelectProfile: (String) -> Unit,
    onSetKeepScreenOn: (Boolean) -> Unit,
    onSetHaptics: (Boolean) -> Unit,
    onSetDimMode: (Boolean) -> Unit,
    onReconnect: () -> Unit,
    onPairNewPc: () -> Unit,
    onUnpair: () -> Unit
) {
    Dialog(
        onDismissRequest = onDismiss,
        properties = DialogProperties(usePlatformDefaultWidth = false)
    ) {
        Column(
            modifier = Modifier
                .fillMaxWidth(0.72f)
                .clip(RoundedCornerShape(22.dp))
                .background(DeckColors.BezelBg)
                .border(1.dp, DeckColors.BorderStrong, RoundedCornerShape(22.dp))
                .padding(20.dp)
                .verticalScroll(rememberScrollState()),
            verticalArrangement = Arrangement.spacedBy(12.dp)
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Column {
                    Text("PocketDeck Settings", color = DeckColors.TextPrimary, fontSize = 18.sp, fontWeight = FontWeight.Bold)
                    val hostLabel = state.savedHost?.let { "${it.name} (${it.host}:${it.port})" } ?: "Not paired"
                    val statusLabel = when (state.connectionStatus) {
                        ConnectionStatus.CONNECTED -> "Connected"
                        ConnectionStatus.CONNECTING -> "Connecting..."
                        ConnectionStatus.RECONNECTING -> "Reconnecting..."
                        ConnectionStatus.AUTH_FAILED -> "Auth failed"
                        ConnectionStatus.DISCONNECTED -> "Disconnected"
                    }
                    Text("$statusLabel • $hostLabel", color = DeckColors.TextSecondary, fontSize = 12.sp)
                }
                OutlinedButton(onClick = onDismiss, shape = RoundedCornerShape(10.dp)) {
                    Text("Done", color = DeckColors.TextPrimary)
                }
            }

            HorizontalDivider(color = DeckColors.BorderSubtle)

            // Profiles
            val profiles = state.deck?.profiles.orEmpty()
            if (profiles.size > 1) {
                Text("Deck Profile", color = DeckColors.TextSecondary, fontSize = 12.sp, fontWeight = FontWeight.SemiBold)
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    for (prof in profiles) {
                        val active = prof.id == state.activeProfile?.id
                        Box(
                            modifier = Modifier
                                .clip(RoundedCornerShape(10.dp))
                                .background(if (active) DeckColors.AccentBlue.copy(alpha = 0.25f) else DeckColors.KeyDefault)
                                .border(
                                    1.dp,
                                    if (active) DeckColors.AccentBlue else DeckColors.BorderSubtle,
                                    RoundedCornerShape(10.dp)
                                )
                                .clickable { onSelectProfile(prof.id) }
                                .padding(horizontal = 12.dp, vertical = 7.dp)
                        ) {
                            Text(prof.name, color = DeckColors.TextPrimary, fontSize = 13.sp)
                        }
                    }
                }
                HorizontalDivider(color = DeckColors.BorderSubtle)
            }

            // Toggles
            SettingToggleRow("Keep screen awake", state.keepScreenOn, onSetKeepScreenOn)
            SettingToggleRow("Tactile haptic clicks", state.hapticsEnabled, onSetHaptics)
            SettingToggleRow("Night dim mode", state.dimMode, onSetDimMode)

            HorizontalDivider(color = DeckColors.BorderSubtle)

            // Connection Actions
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                Button(
                    onClick = {
                        onReconnect()
                        onDismiss()
                    },
                    colors = ButtonDefaults.buttonColors(containerColor = DeckColors.AccentBlue),
                    shape = RoundedCornerShape(10.dp),
                    modifier = Modifier.weight(1f)
                ) {
                    Text("Reconnect")
                }

                OutlinedButton(
                    onClick = {
                        onDismiss()
                        onPairNewPc()
                    },
                    shape = RoundedCornerShape(10.dp),
                    modifier = Modifier.weight(1f)
                ) {
                    Text("Pair Another PC", color = DeckColors.TextPrimary)
                }

                OutlinedButton(
                    onClick = {
                        onDismiss()
                        onUnpair()
                    },
                    shape = RoundedCornerShape(10.dp)
                ) {
                    Text("Unpair", color = Color(0xFFF87171))
                }
            }
        }
    }
}

@Composable
private fun SettingToggleRow(
    label: String,
    checked: Boolean,
    onCheckedChange: (Boolean) -> Unit
) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically
    ) {
        Text(label, color = DeckColors.TextPrimary, fontSize = 14.sp)
        Switch(checked = checked, onCheckedChange = onCheckedChange)
    }
}
