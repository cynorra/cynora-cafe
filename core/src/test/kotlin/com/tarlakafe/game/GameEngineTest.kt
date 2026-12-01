package com.tarlakafe.game

import com.tarlakafe.game.model.CropId
import com.tarlakafe.game.model.EconomyCatalog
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

class GameEngineTest {

    @Test
    fun farmPlantWaterHarvestNeverRots() {
        val state = GameState(coins = 100, cropsInventory = mutableMapOf())
        val engine = GameEngine(state)
        val t0 = 1_700_000_000_000L

        val plant = engine.plantCrop(0, CropId.WHEAT, t0)
        assertTrue(plant.ok)
        assertFalse(state.farmPlots[0].isEmpty())

        val initialDuration = state.farmPlots[0].durationMs
        val water = engine.waterPlot(0, t0 + 10_000L)
        assertTrue(water.ok)
        assertTrue(state.farmPlots[0].durationMs < initialDuration)

        // Cannot harvest early
        assertFalse(engine.harvestPlot(0, t0 + 10_000L).ok)

        // 48 hours later: crops never rot, still harvestable!
        val t48h = t0 + 48L * 3600 * 1000
        val harvest = engine.harvestPlot(0, t48h)
        assertTrue(harvest.ok)
        assertEquals(2, engine.cropCount(CropId.WHEAT))
        assertTrue(state.farmPlots[0].isEmpty())
        assertEquals(GameEngine.XP_HARVEST, state.xp)
    }

    @Test
    fun kitchenCookAndCafeServeUpdatesCustomerMemory() {
        val state = GameState(
            coins = 100,
            cropsInventory = mutableMapOf(CropId.WHEAT.name to 4, CropId.TOMATO.name to 2),
            recipesInventory = mutableMapOf()
        )
        val engine = GameEngine(state)
        val t0 = 1_700_000_000_000L

        // Cook Bread (2 wheat) -> Grilled Sandwich (1 bread + 1 tomato)
        assertTrue(engine.cookRecipe(RecipeId.BREAD).ok)
        assertEquals(2, engine.cropCount(CropId.WHEAT))
        assertEquals(1, engine.recipeCount(RecipeId.BREAD))

        assertTrue(engine.cookRecipe(RecipeId.GRILLED_SANDWICH).ok)
        assertEquals(0, engine.recipeCount(RecipeId.BREAD))
        assertEquals(1, engine.recipeCount(RecipeId.GRILLED_SANDWICH))

        // Spawn customers at 2 tables
        engine.spawnCustomersIfNeeded(t0, isTurkish = true)
        assertEquals(2, state.cafeOrders.size)

        val order = state.cafeOrders.first()
        val orderedRecipe = RecipeId.valueOf(order.recipeId)
        state.recipesInventory[orderedRecipe.name] = 1

        // Reply warmly before serving
        val reply = engine.replyToCustomer(order.tableIndex, 1, isTurkish = true)
        assertTrue(reply.ok)
        assertTrue(order.replied)
        assertTrue(order.replyBonusCoins > 0)

        val coinsBefore = state.coins
        val serve = engine.serveOrder(order.tableIndex, t0 + 60_000L, isTurkish = true)
        assertTrue(serve.ok)
        assertTrue(state.coins > coinsBefore)
        assertEquals(1, state.totalOrdersServed)

        val mem = state.customerMemory[order.characterId]
        assertNotNull(mem)
        assertEquals(1, mem?.visits)
        assertEquals(orderedRecipe.name, mem?.lastOrders?.last())
        assertTrue(mem?.oneLineMemory?.isNotBlank() == true)
    }

    @Test
    fun starLevelThreeUnlocksThirdMenuSlot() {
        val state = GameState(starLevel = 1, xp = 0, menuSlots = 2)
        val engine = GameEngine(state)

        val leveled = engine.addXp(200)
        assertTrue(leveled)
        assertEquals(3, state.starLevel)
        assertEquals(3, state.menuSlots)
    }

    @Test
    fun sharedTreasuryInvestmentsApplyToFarmAndCafe() {
        val state = GameState(coins = 500, starLevel = 2)
        val engine = GameEngine(state)

        assertEquals(4, state.farmPlots.size)
        assertTrue(engine.purchaseUpgrade(UpgradeId.FARM_PLOT).ok)
        assertEquals(5, state.farmPlots.size)

        assertEquals(2, state.cafeTables)
        assertTrue(engine.purchaseUpgrade(UpgradeId.CAFE_TABLE).ok)
        assertEquals(3, state.cafeTables)

        assertEquals(0, state.decorScore)
        assertTrue(engine.purchaseUpgrade(UpgradeId.DECOR_HERB_SHELF).ok)
        assertEquals(2, state.decorScore)
    }

    @Test
    fun offlineSummaryCapsAtEightHoursAndDoublesWithAd() {
        val t0 = 1_700_000_000_000L
        val state = GameState(coins = 50, lastSavedEpochMs = t0)
        val engine = GameEngine(state)

        // Too short (< 5 min) -> null
        assertNull(engine.calculateOfflineSummary(t0 + 2 * 60_000L))

        // 20 hours away -> capped at 8 hours (480 minutes)
        val summary = engine.calculateOfflineSummary(t0 + 20L * 3600 * 1000)
        assertNotNull(summary)
        assertEquals(EconomyCatalog.MAX_OFFLINE_HOURS * 60, summary!!.elapsedMinutes)
        assertTrue(summary.baseCoinsEarned > 0)

        val doubled = engine.claimOfflineSummary(summary, doubledByAd = true)
        assertEquals(summary.baseCoinsEarned * 2, doubled)
        assertEquals(50 + doubled, state.coins)
    }

    @Test
    fun dailyFreeGemCapEnforced() {
        val state = GameState(gems = 0)
        val engine = GameEngine(state)
        val day1 = 1_700_000_000_000L

        repeat(EconomyCatalog.MAX_DAILY_FREE_GEMS) {
            assertTrue(engine.claimDailyRewardedGem(day1).ok)
        }
        assertFalse(engine.claimDailyRewardedGem(day1).ok)
        assertEquals(EconomyCatalog.MAX_DAILY_FREE_GEMS, state.gems)

        // Next day resets cap
        val day2 = day1 + 24L * 3600 * 1000
        assertTrue(engine.claimDailyRewardedGem(day2).ok)
    }

    @Test
    fun expandedGameStateRoundTripsThroughLocalSaveManager() {
        val state = GameState(coins = 333, starLevel = 3, xp = 195)
        val engine = GameEngine(state)
        val t0 = 1_700_000_000_000L
        engine.plantCrop(0, CropId.WHEAT, t0)
        engine.spawnCustomersIfNeeded(t0, isTurkish = false)

        val manager = LocalSaveManager()
        val raw = manager.serialize(state)
        val restored = manager.deserialize(raw)

        assertNotNull(restored)
        assertEquals(333, restored!!.coins)
        assertEquals(CropId.WHEAT.name, restored.farmPlots[0].cropId)
        assertEquals(2, restored.cafeOrders.size)
    }
}
