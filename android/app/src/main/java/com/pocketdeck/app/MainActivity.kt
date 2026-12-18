package com.pocketdeck.app

import android.os.Bundle
import android.view.WindowManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.core.view.WindowCompat
import androidx.core.view.WindowInsetsCompat
import androidx.core.view.WindowInsetsControllerCompat
import androidx.lifecycle.viewmodel.compose.viewModel
import com.pocketdeck.app.ui.DeckViewModel
import com.pocketdeck.app.ui.screens.DeckScreen
import com.pocketdeck.app.ui.screens.PairingScreen
import com.pocketdeck.app.ui.screens.SettingsDialog
import com.pocketdeck.app.ui.theme.PocketDeckTheme

class MainActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        enterImmersiveMode()

        setContent {
            PocketDeckTheme {
                PocketDeckApp(
                    onKeepScreenOnChanged = { keepOn ->
                        if (keepOn) {
                            window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
                        } else {
                            window.clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
                        }
                    }
                )
            }
        }
    }

    override fun onWindowFocusChanged(hasFocus: Boolean) {
        super.onWindowFocusChanged(hasFocus)
        if (hasFocus) {
            enterImmersiveMode()
        }
    }

    private fun enterImmersiveMode() {
        WindowCompat.setDecorFitsSystemWindows(window, false)
        val controller = WindowInsetsControllerCompat(window, window.decorView)
        controller.hide(WindowInsetsCompat.Type.systemBars())
        controller.systemBarsBehavior =
            WindowInsetsControllerCompat.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
    }
}

@Composable
private fun PocketDeckApp(
    onKeepScreenOnChanged: (Boolean) -> Unit,
    vm: DeckViewModel = viewModel()
) {
    val state by vm.uiState.collectAsState()
    var showSettings by remember { mutableStateOf(false) }

    LaunchedEffect(state.keepScreenOn) {
        onKeepScreenOnChanged(state.keepScreenOn)
    }

    if (state.savedHost == null || state.showPairingOverride) {
        PairingScreen(
            existingHost = state.savedHost,
            canCancel = state.savedHost != null,
            onQrScanned = vm::pairFromQrContent,
            onManualConnect = { host, port, token -> vm.connectManual(host, port, token) },
            onCancel = vm::closePairingScreen
        )
    } else {
        DeckScreen(
            state = state,
            onButtonPress = vm::onButtonPressed,
            onNavigateBack = vm::navigateBack,
            onSelectPage = { pageId -> vm.navigateToPage(pageId, pushToStack = false) },
            onToggleDim = { vm.setDimMode(!state.dimMode) },
            onReconnect = vm::reconnectNow,
            onOpenSettings = { showSettings = true }
        )

        if (showSettings) {
            SettingsDialog(
                state = state,
                onDismiss = { showSettings = false },
                onSelectProfile = vm::selectProfile,
                onSetKeepScreenOn = vm::setKeepScreenOn,
                onSetHaptics = vm::setHapticsEnabled,
                onSetDimMode = vm::setDimMode,
                onReconnect = vm::reconnectNow,
                onPairNewPc = vm::openPairingScreen,
                onUnpair = vm::unpairHost
            )
        }
    }
}
