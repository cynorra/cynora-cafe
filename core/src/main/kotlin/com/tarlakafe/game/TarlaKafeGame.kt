package com.tarlakafe.game

import com.badlogic.gdx.Game
import com.tarlakafe.game.i18n.Strings
import com.tarlakafe.game.model.AiDialogueService
import com.tarlakafe.game.model.GameEngine
import com.tarlakafe.game.model.GameState
import com.tarlakafe.game.model.OfflineSummary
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
    lateinit var engine: GameEngine
        private set
    lateinit var aiDialogue: AiDialogueService
        private set

    var pendingOfflineSummary: OfflineSummary? = null

    override fun create() {
        saveManager = LocalSaveManager()
        state = saveManager.loadLocal()
        refreshLocale()
        engine = GameEngine(state)
        aiDialogue = AiDialogueService(state)

        val nowMs = System.currentTimeMillis()
        pendingOfflineSummary = engine.calculateOfflineSummary(nowMs)
        engine.spawnCustomersIfNeeded(nowMs, strings.isTurkish)

        setScreen(HomeScreen(this))
    }

    fun refreshLocale() {
        val isTr = when (state.languageOverride) {
            "tr" -> true
            "en" -> false
            else -> platform.isTurkishLocale()
        }
        strings = Strings(isTurkish = isTr)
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
