package com.tarlakafe.game

import com.tarlakafe.game.model.CropId
import com.tarlakafe.game.model.GameEngine
import com.tarlakafe.game.model.GameState
import com.tarlakafe.game.model.RecipeId
import com.tarlakafe.game.model.UpgradeId
import com.tarlakafe.game.save.LocalSaveManager
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class TutorialAndDecorTest {

    @Test
    fun fourStepTutorialGrantsCompletionReward() {
        val t0 = 1_700_000_000_000L
        val state = GameState(
            coins = 100,
            gems = 5,
            cropsInventory = mutableMapOf(CropId.WHEAT.name to 4),
            recipesInventory = mutableMapOf()
        )
        val engine = GameEngine(state)

        assertTrue(engine.isTutorialActive())
        assertEquals(0, state.tutorialStep)

        // Step 0 -> 1: Harvest 1 crop
        assertTrue(engine.plantCrop(0, CropId.WHEAT, t0).ok)
        assertTrue(engine.harvestPlot(0, t0 + 10 * 60_000L).ok)
        assertEquals(1, state.tutorialStep)

        // Step 1 -> 2: Cook 1 dish
        assertTrue(engine.cookRecipe(RecipeId.BREAD).ok)
        assertEquals(2, state.tutorialStep)

        // Step 2 -> 3: Serve 1 regular
        engine.spawnCustomersIfNeeded(t0, isTurkish = true)
        val order = state.cafeOrders.first()
        state.recipesInventory[order.recipeId] = 1
        assertTrue(engine.serveOrder(order.tableIndex, t0 + 60_000L, isTurkish = true).ok)
        assertEquals(3, state.tutorialStep)

        // Step 3 -> 4 (Done): Buy 1 upgrade -> grants +50 coins, +2 gems
        val coinsBefore = state.coins
        val gemsBefore = state.gems
        val buy = engine.purchaseUpgrade(UpgradeId.DECOR_HERB_SHELF)
        assertTrue(buy.ok)
        assertFalse(engine.isTutorialActive())
        assertEquals(GameState.TUTORIAL_DONE, state.tutorialStep)
        assertEquals(coinsBefore - 65 + GameEngine.TUTORIAL_REWARD_COINS, state.coins)
        assertEquals(gemsBefore + GameEngine.TUTORIAL_REWARD_GEMS, state.gems)
    }

    @Test
    fun decorPlacementRequiresOwnershipAndMovesCleanly() {
        val state = GameState(coins = 200, starLevel = 2)
        val engine = GameEngine(state)

        // Cannot place unowned decor
        assertFalse(engine.placeDecorInSlot(0, UpgradeId.DECOR_HERB_SHELF).ok)

        // Buy and place in slot 0
        assertTrue(engine.purchaseUpgrade(UpgradeId.DECOR_HERB_SHELF).ok)
        assertTrue(engine.placeDecorInSlot(0, UpgradeId.DECOR_HERB_SHELF).ok)
        assertEquals(UpgradeId.DECOR_HERB_SHELF.name, state.decorPlacements["0"])

        // Moving to slot 2 removes from slot 0
        assertTrue(engine.placeDecorInSlot(2, UpgradeId.DECOR_HERB_SHELF).ok)
        assertNull(state.decorPlacements["0"])
        assertEquals(UpgradeId.DECOR_HERB_SHELF.name, state.decorPlacements["2"])

        // Clear slot 2
        assertTrue(engine.placeDecorInSlot(2, null).ok)
        assertNull(state.decorPlacements["2"])
    }

    @Test
    fun settingsAndDecorPlacementsPersistInSave() {
        val state = GameState(
            soundEnabled = false,
            musicEnabled = false,
            notificationsEnabled = true,
            languageOverride = "tr",
            tutorialStep = 2
        )
        state.decorPlacements["1"] = UpgradeId.DECOR_HERB_SHELF.name

        val manager = LocalSaveManager()
        val restored = manager.deserialize(manager.serialize(state))

        assertNotNull(restored)
        assertFalse(restored!!.soundEnabled)
        assertFalse(restored.musicEnabled)
        assertTrue(restored.notificationsEnabled)
        assertEquals("tr", restored.languageOverride)
        assertEquals(2, restored.tutorialStep)
        assertEquals(UpgradeId.DECOR_HERB_SHELF.name, restored.decorPlacements["1"])
    }
}
