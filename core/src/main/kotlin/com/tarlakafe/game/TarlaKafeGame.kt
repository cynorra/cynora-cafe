package com.tarlakafe.game

import com.badlogic.gdx.Game
import com.tarlakafe.game.i18n.Strings
import com.tarlakafe.game.model.GameState
import com.tarlakafe.game.platform.NoOpPlatformServices
import com.tarlakafe.game.platform.PlatformServices
import com.tarlakafe.game.save.LocalSaveManager
import com.tarlakafe.game.screen.HomeScreen

class TarlaKafeGame(
    val platform: PlatformServices = NoOpPlatformServices
) : Game() {

    lateinit var strings: Strings
        private set
    lateinit var saveManager: LocalSaveManager
        private set
    lateinit var state: GameState
        private set

    override fun create() {
        strings = Strings(isTurkish = platform.isTurkishLocale())
        saveManager = LocalSaveManager()
        state = saveManager.loadLocal()
        setScreen(HomeScreen(this))
    }

    fun persistState() {
        val raw = saveManager.saveLocal(state)
        if (saveManager.shouldSyncToCloud()) {
            platform.syncSaveToCloud(raw) { ok, _ ->
                if (ok) saveManager.markCloudSynced()
            }
        }
    }

    override fun pause() {
        super.pause()
        if (::state.isInitialized) {
            persistState()
        }
    }
}
