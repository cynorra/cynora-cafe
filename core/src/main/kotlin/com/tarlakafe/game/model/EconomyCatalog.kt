package com.tarlakafe.game.model

enum class CropId {
    WHEAT,
    TOMATO,
    STRAWBERRY,
    EGG,
    MILK,
    COFFEE
}

enum class RecipeId {
    BREAD,
    BLACK_COFFEE,
    TOMATO_SOUP,
    GRILLED_SANDWICH,
    OMELETTE,
    STRAWBERRY_LEMONADE,
    LATTE,
    MILKSHAKE,
    STRAWBERRY_TART
}

data class CropDef(
    val id: CropId,
    val nameEn: String,
    val nameTr: String,
    val durationSeconds: Int,
    val yieldPerHarvest: Int,
    val unitValueCoins: Int,
    val unlockStar: Int
)

data class RecipeDef(
    val id: RecipeId,
    val nameEn: String,
    val nameTr: String,
    val cropIngredients: Map<CropId, Int> = emptyMap(),
    val recipeIngredients: Map<RecipeId, Int> = emptyMap(),
    val sellCoins: Int,
    val unlockStar: Int
)

/**
 * Initial v1 economy catalog from Tab 1.pdf:
 * 6 crops, 9 base recipes + weekly rotating seasonal special (+20% bonus).
 */
object EconomyCatalog {
    const val MAX_OFFLINE_HOURS = 8
    const val SEASONAL_BONUS_MULTIPLIER = 1.20f
    const val MAX_DAILY_FREE_GEMS = 6

    val crops: List<CropDef> = listOf(
        CropDef(CropId.WHEAT, "Wheat", "Buğday", durationSeconds = 5 * 60, yieldPerHarvest = 2, unitValueCoins = 4, unlockStar = 1),
        CropDef(CropId.TOMATO, "Tomato", "Domates", durationSeconds = 15 * 60, yieldPerHarvest = 2, unitValueCoins = 10, unlockStar = 1),
        CropDef(CropId.STRAWBERRY, "Strawberry", "Çilek", durationSeconds = 30 * 60, yieldPerHarvest = 2, unitValueCoins = 18, unlockStar = 2),
        CropDef(CropId.EGG, "Egg", "Yumurta", durationSeconds = 45 * 60, yieldPerHarvest = 1, unitValueCoins = 22, unlockStar = 2),
        CropDef(CropId.MILK, "Milk", "Süt", durationSeconds = 60 * 60, yieldPerHarvest = 1, unitValueCoins = 30, unlockStar = 3),
        CropDef(CropId.COFFEE, "Coffee", "Kahve", durationSeconds = 4 * 60 * 60, yieldPerHarvest = 3, unitValueCoins = 20, unlockStar = 3)
    )

    val recipes: List<RecipeDef> = listOf(
        RecipeDef(
            id = RecipeId.BREAD,
            nameEn = "Bread",
            nameTr = "Ekmek",
            cropIngredients = mapOf(CropId.WHEAT to 2),
            sellCoins = 14,
            unlockStar = 1
        ),
        RecipeDef(
            id = RecipeId.BLACK_COFFEE,
            nameEn = "Black coffee",
            nameTr = "Sade kahve",
            cropIngredients = mapOf(CropId.COFFEE to 1),
            sellCoins = 38,
            unlockStar = 3
        ),
        RecipeDef(
            id = RecipeId.TOMATO_SOUP,
            nameEn = "Tomato soup",
            nameTr = "Domates çorbası",
            cropIngredients = mapOf(CropId.TOMATO to 2),
            sellCoins = 40,
            unlockStar = 1
        ),
        RecipeDef(
            id = RecipeId.GRILLED_SANDWICH,
            nameEn = "Grilled sandwich",
            nameTr = "Tost",
            cropIngredients = mapOf(CropId.TOMATO to 1),
            recipeIngredients = mapOf(RecipeId.BREAD to 1),
            sellCoins = 38,
            unlockStar = 1
        ),
        RecipeDef(
            id = RecipeId.OMELETTE,
            nameEn = "Omelette",
            nameTr = "Omlet",
            cropIngredients = mapOf(CropId.EGG to 1, CropId.TOMATO to 1),
            sellCoins = 48,
            unlockStar = 2
        ),
        RecipeDef(
            id = RecipeId.STRAWBERRY_LEMONADE,
            nameEn = "Strawberry lemonade",
            nameTr = "Çilekli limonata",
            cropIngredients = mapOf(CropId.STRAWBERRY to 2),
            sellCoins = 60,
            unlockStar = 2
        ),
        RecipeDef(
            id = RecipeId.LATTE,
            nameEn = "Latte",
            nameTr = "Latte",
            cropIngredients = mapOf(CropId.MILK to 1, CropId.COFFEE to 1),
            sellCoins = 80,
            unlockStar = 3
        ),
        RecipeDef(
            id = RecipeId.MILKSHAKE,
            nameEn = "Milkshake",
            nameTr = "Milkshake",
            cropIngredients = mapOf(CropId.MILK to 1, CropId.STRAWBERRY to 2),
            sellCoins = 110,
            unlockStar = 3
        ),
        RecipeDef(
            id = RecipeId.STRAWBERRY_TART,
            nameEn = "Strawberry tart",
            nameTr = "Çilekli tart",
            cropIngredients = mapOf(CropId.STRAWBERRY to 2, CropId.EGG to 1),
            recipeIngredients = mapOf(RecipeId.BREAD to 1),
            sellCoins = 130,
            unlockStar = 4
        )
    )

    private val cropMap = crops.associateBy { it.id }
    private val recipeMap = recipes.associateBy { it.id }

    fun crop(id: CropId): CropDef = cropMap.getValue(id)
    fun recipe(id: RecipeId): RecipeDef = recipeMap.getValue(id)

    fun rawMaterialCostCoins(recipeId: RecipeId): Int {
        val def = recipe(recipeId)
        val cropCost = def.cropIngredients.entries.sumOf { (cropId, qty) ->
            crop(cropId).unitValueCoins * qty
        }
        val subRecipeCost = def.recipeIngredients.entries.sumOf { (subId, qty) ->
            recipe(subId).sellCoins * qty
        }
        return cropCost + subRecipeCost
    }
}
