package com.pocketdeck.app.ui.screens

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.compose.foundation.background
import androidx.compose.foundation.border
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
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Close
import androidx.compose.material.icons.rounded.QrCodeScanner
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.OutlinedTextFieldDefaults
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.journeyapps.barcodescanner.ScanContract
import com.journeyapps.barcodescanner.ScanOptions
import com.pocketdeck.app.model.SavedHost
import com.pocketdeck.app.ui.theme.DeckColors

@Composable
fun PairingScreen(
    existingHost: SavedHost?,
    canCancel: Boolean,
    onQrScanned: (String) -> Result<SavedHost>,
    onManualConnect: (host: String, port: String, token: String) -> Result<SavedHost>,
    onCancel: () -> Unit
) {
    var hostInput by remember { mutableStateOf(existingHost?.host ?: "") }
    var portInput by remember { mutableStateOf((existingHost?.port ?: 5178).toString()) }
    var tokenInput by remember { mutableStateOf(existingHost?.token ?: "") }
    var errorMsg by remember { mutableStateOf<String?>(null) }

    val qrLauncher = rememberLauncherForActivityResult(ScanContract()) { result ->
        val contents = result.contents
        if (!contents.isNullOrBlank()) {
            val res = onQrScanned(contents)
            res.onFailure { err ->
                errorMsg = "Invalid PocketDeck QR code: ${err.message}"
            }
        }
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(DeckColors.ChassisBg)
            .padding(20.dp)
    ) {
        if (canCancel) {
            IconButton(
                onClick = onCancel,
                modifier = Modifier.align(Alignment.TopEnd)
            ) {
                Icon(Icons.Rounded.Close, contentDescription = "Close", tint = DeckColors.TextSecondary)
            }
        }

        Row(
            modifier = Modifier
                .fillMaxSize()
                .padding(horizontal = 8.dp),
            horizontalArrangement = Arrangement.spacedBy(20.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            // Left: Brand + QR Scan CTA
            Column(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxHeight()
                    .clip(RoundedCornerShape(22.dp))
                    .background(DeckColors.BezelBg)
                    .border(1.dp, DeckColors.BorderSubtle, RoundedCornerShape(22.dp))
                    .padding(22.dp),
                verticalArrangement = Arrangement.Center
            ) {
                Text(
                    text = "PocketDeck",
                    color = DeckColors.TextPrimary,
                    fontSize = 26.sp,
                    fontWeight = FontWeight.Bold
                )
                Spacer(modifier = Modifier.height(6.dp))
                Text(
                    text = "Open PocketDeck on your Windows PC, click \"Pair Phone (QR)\", and scan the code on your screen.",
                    color = DeckColors.TextSecondary,
                    fontSize = 13.sp,
                    lineHeight = 19.sp
                )
                Spacer(modifier = Modifier.height(20.dp))

                Button(
                    onClick = {
                        errorMsg = null
                        val options = ScanOptions().apply {
                            setDesiredBarcodeFormats(ScanOptions.QR_CODE)
                            setPrompt("Point at the PocketDeck QR code on your PC")
                            setBeepEnabled(false)
                            setOrientationLocked(false)
                        }
                        qrLauncher.launch(options)
                    },
                    colors = ButtonDefaults.buttonColors(containerColor = DeckColors.AccentBlue),
                    shape = RoundedCornerShape(14.dp),
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(52.dp)
                ) {
                    Icon(Icons.Rounded.QrCodeScanner, contentDescription = null, modifier = Modifier.size(22.dp))
                    Spacer(modifier = Modifier.width(10.dp))
                    Text("Scan Pairing QR Code", fontSize = 15.sp, fontWeight = FontWeight.SemiBold)
                }

                if (errorMsg != null) {
                    Spacer(modifier = Modifier.height(12.dp))
                    Text(
                        text = errorMsg!!,
                        color = Color(0xFFFCA5A5),
                        fontSize = 12.sp
                    )
                }
            }

            // Right: Manual Connection Card
            Column(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxHeight()
                    .clip(RoundedCornerShape(22.dp))
                    .background(DeckColors.BezelBg)
                    .border(1.dp, DeckColors.BorderSubtle, RoundedCornerShape(22.dp))
                    .padding(20.dp)
                    .verticalScroll(rememberScrollState()),
                verticalArrangement = Arrangement.Center
            ) {
                Text(
                    text = "Manual Connection",
                    color = DeckColors.TextPrimary,
                    fontSize = 16.sp,
                    fontWeight = FontWeight.SemiBold
                )
                Spacer(modifier = Modifier.height(12.dp))

                val fieldColors = OutlinedTextFieldDefaults.colors(
                    focusedBorderColor = DeckColors.AccentBlue,
                    unfocusedBorderColor = DeckColors.BorderStrong,
                    focusedTextColor = DeckColors.TextPrimary,
                    unfocusedTextColor = DeckColors.TextPrimary,
                    focusedLabelColor = DeckColors.AccentBlue,
                    unfocusedLabelColor = DeckColors.TextSecondary
                )

                Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                    OutlinedTextField(
                        value = hostInput,
                        onValueChange = { hostInput = it },
                        label = { Text("PC LAN IP", fontSize = 12.sp) },
                        placeholder = { Text("192.168.1.42", fontSize = 12.sp) },
                        singleLine = true,
                        colors = fieldColors,
                        modifier = Modifier.weight(2f)
                    )
                    OutlinedTextField(
                        value = portInput,
                        onValueChange = { portInput = it },
                        label = { Text("Port", fontSize = 12.sp) },
                        singleLine = true,
                        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                        colors = fieldColors,
                        modifier = Modifier.weight(1f)
                    )
                }

                Spacer(modifier = Modifier.height(10.dp))

                OutlinedTextField(
                    value = tokenInput,
                    onValueChange = { tokenInput = it },
                    label = { Text("Pairing Token", fontSize = 12.sp) },
                    singleLine = true,
                    colors = fieldColors,
                    modifier = Modifier.fillMaxWidth()
                )

                Spacer(modifier = Modifier.height(14.dp))

                OutlinedButton(
                    onClick = {
                        errorMsg = null
                        onManualConnect(hostInput, portInput, tokenInput).onFailure { err ->
                            errorMsg = err.message
                        }
                    },
                    shape = RoundedCornerShape(12.dp),
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(46.dp)
                ) {
                    Text("Connect Manually", color = DeckColors.TextPrimary, fontWeight = FontWeight.SemiBold)
                }
            }
        }
    }
}
