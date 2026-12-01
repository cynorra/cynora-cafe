package com.tarlakafe.game.model

/**
 * Offline-first versioned player state.
 * Keep no-arg defaults so libGDX Json can serialize/deserialize cleanly.
 */
data class GameState(
    var schemaVersion: Int = CURRENT_SCHEMA_VERSION,
    var coins: Int = 100,
    var gems: Int = 5,
    var starLevel: Int = 1,
    var xp: Int = 0,
    var reputation: Int = 50,
    var menuSlots: Int = 2,
    var cafeTables: Int = 2,
    var storageCapacity: Int = 24,
    var wateringLevel: Int = 1,
    var decorScore: Int = 0,
    var totalOrdersServed: Int = 0,
    var dailyFreeGemsClaimed: Int = 0,
    var lastGemResetDay: Long = 0L,
    var dailyAiLinesUsed: Int = 0,
    var lastAiResetDay: Long = 0L,
    var tutorialStep: Int = 0, // 0=Farm, 1=Kitchen, 2=Cafe, 3=Invest, 4=Done
    var soundEnabled: Boolean = true,
    var musicEnabled: Boolean = true,
    var notificationsEnabled: Boolean = false,
    var languageOverride: String = "", // "", "en", or "tr"
    var lastSavedEpochMs: Long = 0L,
    var cropsInventory: MutableMap<String, Int> = mutableMapOf(
        CropId.WHEAT.name to 4,
        CropId.TOMATO.name to 2
    ),
    var recipesInventory: MutableMap<String, Int> = mutableMapOf(
        RecipeId.BREAD.name to 1
    ),
    var farmPlots: MutableList<FarmPlot> = mutableListOf(
        FarmPlot(index = 0),
        FarmPlot(index = 1),
        FarmPlot(index = 2),
        FarmPlot(index = 3)
    ),
    var activeMenu: MutableList<String> = mutableListOf(
        RecipeId.BREAD.name,
        RecipeId.GRILLED_SANDWICH.name
    ),
    var cafeOrders: MutableList<CafeOrder> = mutableListOf(),
    var unlockedDecor: MutableList<String> = mutableListOf(),
    var decorPlacements: MutableMap<String, String> = mutableMapOf(), // slot "0".."3" -> UpgradeId.name
    var recentSatisfactions: MutableList<Int> = mutableListOf(60, 60, 60),
    var customerMemory: MutableMap<String, CustomerMemory> = mutableMapOf()
) {
    companion object {
        const val CURRENT_SCHEMA_VERSION = 3
        const val TUTORIAL_DONE = 4
    }
}

data class FarmPlot(
    var index: Int = 0,
    var cropId: String = "",
    var plantedAtMs: Long = 0L,
    var durationMs: Long = 0L,
    var watered: Boolean = false
) {
    fun isEmpty(): Boolean = cropId.isBlank()

    fun remainingMs(nowMs: Long): Long {
        if (isEmpty()) return 0L
        val endMs = plantedAtMs + durationMs
        return (endMs - nowMs).coerceAtLeast(0L)
    }

    fun isReady(nowMs: Long): Boolean = !isEmpty() && remainingMs(nowMs) == 0L
}

data class CafeOrder(
    var tableIndex: Int = 0,
    var characterId: String = "",
    var recipeId: String = "",
    var arrivedAtMs: Long = 0L,
    var dialogueLine: String = "",
    var replied: Boolean = false,
    var replyBonusCoins: Int = 0
)

data class CustomerMemory(
    var visits: Int = 0,
    var relationshipLevel: Int = 1,
    var favoriteRecipeId: String = "",
    var lastOrders: MutableList<String> = mutableListOf(),
    var oneLineMemory: String = ""
)

data class OfflineSummary(
    val elapsedMinutes: Int,
    val customersServed: Int,
    val baseCoinsEarned: Int,
    val featuredCharacterId: CharacterId,
    val noteEn: String,
    val noteTr: String
)
