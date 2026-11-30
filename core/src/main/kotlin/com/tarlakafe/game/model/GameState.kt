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
    var lastSavedEpochMs: Long = 0L,
    var cropsInventory: MutableMap<String, Int> = mutableMapOf(
        CropId.WHEAT.name to 4,
        CropId.TOMATO.name to 2
    ),
    var recipesInventory: MutableMap<String, Int> = mutableMapOf(),
    var customerMemory: MutableMap<String, CustomerMemory> = mutableMapOf()
) {
    companion object {
        const val CURRENT_SCHEMA_VERSION = 1
    }
}

data class CustomerMemory(
    var visits: Int = 0,
    var relationshipLevel: Int = 1,
    var favoriteRecipeId: String = "",
    var lastOrders: MutableList<String> = mutableListOf(),
    var oneLineMemory: String = ""
)
