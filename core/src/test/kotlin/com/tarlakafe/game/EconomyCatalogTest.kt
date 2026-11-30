package com.tarlakafe.game

import com.tarlakafe.game.model.CharacterCatalog
import com.tarlakafe.game.model.EconomyCatalog
import com.tarlakafe.game.model.GameState
import com.tarlakafe.game.save.LocalSaveManager
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class EconomyCatalogTest {

    @Test
    fun v1CatalogHasExpectedCounts() {
        assertEquals(6, EconomyCatalog.crops.size)
        assertEquals(9, EconomyCatalog.recipes.size)
        assertEquals(5, CharacterCatalog.characters.size)
    }

    @Test
    fun everyRecipeSellsAboveRawMaterialCost() {
        EconomyCatalog.recipes.forEach { recipe ->
            val rawCost = EconomyCatalog.rawMaterialCostCoins(recipe.id)
            assertTrue(
                "Recipe ${recipe.id} sell (${recipe.sellCoins}) should exceed raw cost ($rawCost)",
                recipe.sellCoins > rawCost
            )
        }
    }

    @Test
    fun localSaveSerializationVerifiesChecksum() {
        val manager = LocalSaveManager()
        val original = GameState(coins = 240, gems = 6, starLevel = 2, xp = 85, reputation = 72)

        val serialized = manager.serialize(original)
        val restored = manager.deserialize(serialized)

        assertNotNull(restored)
        assertEquals(240, restored?.coins)
        assertEquals(6, restored?.gems)
        assertEquals(2, restored?.starLevel)

        // Tampered payload must fail checksum verification
        val tampered = serialized.replace("240", "99999")
        assertNull(manager.deserialize(tampered))
    }
}
