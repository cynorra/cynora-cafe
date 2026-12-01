package com.tarlakafe.game.model

enum class UpgradeId {
    FARM_PLOT,
    WATERING_CAN,
    STORAGE_EXPANSION,
    CAFE_TABLE,
    DECOR_HERB_SHELF,
    DECOR_FAIRY_LIGHTS,
    DECOR_WINDOW_BENCH,
    DECOR_COFFEE_ART
}

data class UpgradeDef(
    val id: UpgradeId,
    val category: String, // "FARM" or "CAFE"
    val nameEn: String,
    val nameTr: String,
    val descEn: String,
    val descTr: String,
    val costCoins: Int,
    val minStar: Int,
    val purchased: Boolean = false,
    val maxed: Boolean = false
)

data class ServeResult(
    val ok: Boolean,
    val baseCoins: Int = 0,
    val tipCoins: Int = 0,
    val totalCoins: Int = 0,
    val xpGained: Int = 0,
    val leveledUp: Boolean = false,
    val seasonalBonusApplied: Boolean = false,
    val characterId: CharacterId? = null,
    val messageEn: String = "",
    val messageTr: String = ""
)

data class ActionResult(
    val ok: Boolean,
    val messageEn: String = "",
    val messageTr: String = "",
    val leveledUp: Boolean = false
)

/**
 * Pure Kotlin core gameplay engine for Tarla & Kafe.
 * All time-dependent methods accept [nowMs] so simulation is 100% deterministic in tests.
 */
class GameEngine(
    val state: GameState
) {
    companion object {
        const val MAX_FARM_PLOTS = 8
        const val MAX_WATERING_LEVEL = 4
        const val MAX_CAFE_TABLES = 4
        const val MAX_DECOR_SLOTS = 4
        const val XP_HARVEST = 8
        const val XP_COOK = 12
        const val XP_SERVE = 18
        const val TUTORIAL_REWARD_COINS = 50
        const val TUTORIAL_REWARD_GEMS = 2
        const val MIN_OFFLINE_MINUTES = 5

        fun xpThresholdForStar(star: Int): Int = when {
            star <= 1 -> 0
            star == 2 -> 60
            star == 3 -> 180
            star == 4 -> 400
            else -> 400 + (star - 4) * 300
        }

        fun seedCostCoins(cropId: CropId): Int = when (cropId) {
            CropId.WHEAT -> 0 // Always free so player can never soft-lock
            CropId.TOMATO -> 4
            CropId.STRAWBERRY -> 8
            CropId.EGG -> 10
            CropId.MILK -> 14
            CropId.COFFEE -> 16
        }
    }

    init {
        ensureDefaults()
    }

    fun ensureDefaults() {
        if (state.farmPlots.isEmpty()) {
            repeat(4) { idx -> state.farmPlots.add(FarmPlot(index = idx)) }
        }
        if (state.storageCapacity < 20) state.storageCapacity = 24
        if (state.wateringLevel < 1) state.wateringLevel = 1
        if (state.cafeTables < 2) state.cafeTables = 2
        if (state.menuSlots < 2) state.menuSlots = 2
        if (state.starLevel >= 3 && state.menuSlots < 3) state.menuSlots = 3
        if (state.activeMenu.isEmpty()) {
            state.activeMenu.add(RecipeId.BREAD.name)
            state.activeMenu.add(RecipeId.GRILLED_SANDWICH.name)
        }
    }

    // --- Progression ---

    fun xpToNextStar(): Int = xpThresholdForStar(state.starLevel + 1)

    fun addXp(amount: Int): Boolean {
        if (amount <= 0) return false
        state.xp += amount
        var leveledUp = false
        while (state.xp >= xpThresholdForStar(state.starLevel + 1)) {
            state.starLevel += 1
            leveledUp = true
            if (state.starLevel >= 3 && state.menuSlots < 3) {
                state.menuSlots = 3
            }
        }
        return leveledUp
    }

    // --- Inventory ---

    fun totalStoredItems(): Int {
        val crops = state.cropsInventory.values.sum()
        val recipes = state.recipesInventory.values.sum()
        return crops + recipes
    }

    fun freeStorageSpace(): Int = (state.storageCapacity - totalStoredItems()).coerceAtLeast(0)

    fun cropCount(id: CropId): Int = state.cropsInventory[id.name] ?: 0
    fun recipeCount(id: RecipeId): Int = state.recipesInventory[id.name] ?: 0

    // --- Seasonal Menu ---

    fun weeklySeasonalRecipes(nowMs: Long): Set<RecipeId> {
        val weekIndex = ((nowMs / (7L * 24 * 60 * 60 * 1000)) % EconomyCatalog.recipes.size).toInt()
        val first = EconomyCatalog.recipes[weekIndex].id
        val second = EconomyCatalog.recipes[(weekIndex + 3) % EconomyCatalog.recipes.size].id
        return setOf(first, second)
    }

    fun isSeasonal(recipeId: RecipeId, nowMs: Long): Boolean = recipeId in weeklySeasonalRecipes(nowMs)

    fun toggleMenuRecipe(recipeId: RecipeId): ActionResult {
        val def = EconomyCatalog.recipe(recipeId)
        if (def.unlockStar > state.starLevel) {
            return ActionResult(
                false,
                "Unlocks at Star ${def.unlockStar}",
                "${def.unlockStar}. Yıldızda açılır"
            )
        }
        val key = recipeId.name
        if (state.activeMenu.contains(key)) {
            if (state.activeMenu.size <= 1) {
                return ActionResult(
                    false,
                    "Keep at least 1 dish on the menu",
                    "Menüde en az 1 tarif olmalı"
                )
            }
            state.activeMenu.remove(key)
            return ActionResult(
                true,
                "Removed ${def.nameEn} from menu",
                "${def.nameTr} menüden çıkarıldı"
            )
        }
        if (state.activeMenu.size >= state.menuSlots) {
            return ActionResult(
                false,
                "Menu full (${state.menuSlots} slots)",
                "Menü dolu (${state.menuSlots} slot)"
            )
        }
        state.activeMenu.add(key)
        return ActionResult(
            true,
            "Added ${def.nameEn} to Today's Menu",
            "${def.nameTr} Bugünün Menüsüne eklendi"
        )
    }

    // --- Farm ---

    fun effectiveGrowDurationMs(cropId: CropId): Long {
        val baseMs = EconomyCatalog.crop(cropId).durationSeconds * 1000L
        val factor = (1.0f - (state.wateringLevel - 1) * 0.12f).coerceAtLeast(0.55f)
        return (baseMs * factor).toLong().coerceAtLeast(1000L)
    }

    fun plantCrop(plotIndex: Int, cropId: CropId, nowMs: Long): ActionResult {
        val plot = state.farmPlots.getOrNull(plotIndex)
            ?: return ActionResult(false, "Invalid plot", "Geçersiz parsel")
        if (!plot.isEmpty()) {
            return ActionResult(false, "Plot is already planted", "Bu parselde zaten ürün var")
        }
        val def = EconomyCatalog.crop(cropId)
        if (def.unlockStar > state.starLevel) {
            return ActionResult(
                false,
                "${def.nameEn} unlocks at Star ${def.unlockStar}",
                "${def.nameTr} ${def.unlockStar}. Yıldızda açılır"
            )
        }
        val cost = seedCostCoins(cropId)
        if (state.coins < cost) {
            return ActionResult(
                false,
                "Need $cost coins for ${def.nameEn} seeds",
                "${def.nameTr} tohumu için $cost altın gerek"
            )
        }
        state.coins -= cost
        plot.cropId = cropId.name
        plot.plantedAtMs = nowMs
        plot.durationMs = effectiveGrowDurationMs(cropId)
        plot.watered = false
        return ActionResult(
            true,
            "Planted ${def.nameEn}!",
            "${def.nameTr} ekildi!"
        )
    }

    fun waterPlot(plotIndex: Int, nowMs: Long): ActionResult {
        val plot = state.farmPlots.getOrNull(plotIndex)
            ?: return ActionResult(false, "Invalid plot", "Geçersiz parsel")
        if (plot.isEmpty() || plot.isReady(nowMs)) {
            return ActionResult(false, "Nothing to water", "Sulanacak ürün yok")
        }
        if (plot.watered) {
            return ActionResult(false, "Already watered", "Zaten sulandı")
        }
        val remaining = plot.remainingMs(nowMs)
        val reduction = (remaining * 0.25).toLong()
        plot.durationMs = (plot.durationMs - reduction).coerceAtLeast(1000L)
        plot.watered = true
        return ActionResult(
            true,
            "Watered! Growth sped up by 25%",
            "Sulandı! Büyüme %25 hızlandı"
        )
    }

    fun speedUpPlot(plotIndex: Int, useGem: Boolean, nowMs: Long): ActionResult {
        val plot = state.farmPlots.getOrNull(plotIndex)
            ?: return ActionResult(false, "Invalid plot", "Geçersiz parsel")
        if (plot.isEmpty() || plot.isReady(nowMs)) {
            return ActionResult(false, "Plot is already ready", "Parsel zaten hazır")
        }
        if (useGem) {
            if (state.gems < 1) {
                return ActionResult(false, "Not enough gems", "Yeterli elmas yok")
            }
            state.gems -= 1
        }
        plot.plantedAtMs = nowMs - plot.durationMs
        return ActionResult(
            true,
            "Crop is ready to harvest!",
            "Ürün hasada hazır!"
        )
    }

    fun harvestPlot(plotIndex: Int, nowMs: Long): ActionResult {
        val plot = state.farmPlots.getOrNull(plotIndex)
            ?: return ActionResult(false, "Invalid plot", "Geçersiz parsel")
        if (plot.isEmpty()) {
            return ActionResult(false, "Plot is empty", "Parsel boş")
        }
        if (!plot.isReady(nowMs)) {
            return ActionResult(false, "Still growing", "Henüz olgunlaşmadı")
        }
        val cropId = runCatching { CropId.valueOf(plot.cropId) }.getOrNull()
            ?: return ActionResult(false, "Unknown crop", "Bilinmeyen ürün")
        val def = EconomyCatalog.crop(cropId)
        if (freeStorageSpace() < def.yieldPerHarvest) {
            return ActionResult(
                false,
                "Storage full (${totalStoredItems()}/${state.storageCapacity})! Cook or upgrade.",
                "Depo dolu (${totalStoredItems()}/${state.storageCapacity})! Pişir veya büyüt."
            )
        }
        state.cropsInventory[cropId.name] = cropCount(cropId) + def.yieldPerHarvest
        plot.cropId = ""
        plot.plantedAtMs = 0L
        plot.durationMs = 0L
        plot.watered = false
        val leveledUp = addXp(XP_HARVEST)
        advanceTutorialIfAt(0)
        return ActionResult(
            ok = true,
            messageEn = "Harvested +${def.yieldPerHarvest} ${def.nameEn} (+$XP_HARVEST XP)",
            messageTr = "+${def.yieldPerHarvest} ${def.nameTr} hasat edildi (+$XP_HARVEST XP)",
            leveledUp = leveledUp
        )
    }

    // --- Kitchen ---

    fun canCook(recipeId: RecipeId): Boolean {
        val def = EconomyCatalog.recipe(recipeId)
        if (def.unlockStar > state.starLevel) return false
        val hasCrops = def.cropIngredients.all { (cropId, qty) -> cropCount(cropId) >= qty }
        val hasSubRecipes = def.recipeIngredients.all { (subId, qty) -> recipeCount(subId) >= qty }
        if (!hasCrops || !hasSubRecipes) return false
        val consumedCount = def.cropIngredients.values.sum() + def.recipeIngredients.values.sum()
        val netDelta = 1 - consumedCount
        return (totalStoredItems() + netDelta) <= state.storageCapacity
    }

    fun cookRecipe(recipeId: RecipeId): ActionResult {
        val def = EconomyCatalog.recipe(recipeId)
        if (def.unlockStar > state.starLevel) {
            return ActionResult(
                false,
                "${def.nameEn} unlocks at Star ${def.unlockStar}",
                "${def.nameTr} ${def.unlockStar}. Yıldızda açılır"
            )
        }
        if (!canCook(recipeId)) {
            return ActionResult(
                false,
                "Missing ingredients for ${def.nameEn}",
                "${def.nameTr} için malzeme eksik"
            )
        }
        def.cropIngredients.forEach { (cropId, qty) ->
            state.cropsInventory[cropId.name] = (cropCount(cropId) - qty).coerceAtLeast(0)
        }
        def.recipeIngredients.forEach { (subId, qty) ->
            state.recipesInventory[subId.name] = (recipeCount(subId) - qty).coerceAtLeast(0)
        }
        state.recipesInventory[recipeId.name] = recipeCount(recipeId) + 1
        val leveledUp = addXp(XP_COOK)
        advanceTutorialIfAt(1)
        return ActionResult(
            ok = true,
            messageEn = "Cooked ${def.nameEn}! (+$XP_COOK XP)",
            messageTr = "${def.nameTr} pişirildi! (+$XP_COOK XP)",
            leveledUp = leveledUp
        )
    }

    // --- Cafe & Remembering Customers ---

    fun spawnCustomersIfNeeded(nowMs: Long, isTurkish: Boolean) {
        val occupiedTables = state.cafeOrders.map { it.tableIndex }.toSet()
        val seatedChars = state.cafeOrders.map { it.characterId }.toMutableSet()

        val unlockedRecipes = EconomyCatalog.recipes.filter { it.unlockStar <= state.starLevel }
        if (unlockedRecipes.isEmpty()) return

        for (tableIdx in 0 until state.cafeTables) {
            if (tableIdx in occupiedTables) continue

            val availableChars = CharacterCatalog.characters.filter { it.id.name !in seatedChars }
            val pool = if (availableChars.isNotEmpty()) availableChars else CharacterCatalog.characters
            val pickIndex = ((nowMs / 1000L + tableIdx + state.totalOrdersServed) % pool.size).toInt().let {
                if (it < 0) -it else it
            }
            val character = pool[pickIndex]
            seatedChars.add(character.id.name)

            val recipe = chooseRecipeForCharacter(character, unlockedRecipes)
            val line = buildCustomerDialogue(character, recipe, isTurkish)

            state.cafeOrders.add(
                CafeOrder(
                    tableIndex = tableIdx,
                    characterId = character.id.name,
                    recipeId = recipe.id.name,
                    arrivedAtMs = nowMs,
                    dialogueLine = line,
                    replied = false,
                    replyBonusCoins = 0
                )
            )
        }
        state.cafeOrders.sortBy { it.tableIndex }
    }

    private fun chooseRecipeForCharacter(
        character: CharacterCard,
        unlockedRecipes: List<RecipeDef>
    ): RecipeDef {
        val unlockedIds = unlockedRecipes.map { it.id }.toSet()
        val favUnlocked = character.favoriteRecipes.filter { it in unlockedIds }
        val activeUnlocked = state.activeMenu.mapNotNull { runCatching { RecipeId.valueOf(it) }.getOrNull() }
            .filter { it in unlockedIds }

        val overlap = favUnlocked.filter { it in activeUnlocked }
        val chosenId = when {
            overlap.isNotEmpty() -> overlap.first()
            favUnlocked.isNotEmpty() -> favUnlocked.first()
            activeUnlocked.isNotEmpty() -> activeUnlocked.first()
            else -> unlockedRecipes.first().id
        }
        return EconomyCatalog.recipe(chosenId)
    }

    fun buildCustomerDialogue(
        character: CharacterCard,
        orderedRecipe: RecipeDef,
        isTurkish: Boolean
    ): String {
        val memory = state.customerMemory[character.id.name]
        val recipeName = if (isTurkish) orderedRecipe.nameTr else orderedRecipe.nameEn
        val lastRecipeName = memory?.lastOrders?.lastOrNull()?.let { id ->
            runCatching { EconomyCatalog.recipe(RecipeId.valueOf(id)) }.getOrNull()?.let {
                if (isTurkish) it.nameTr else it.nameEn
            }
        }

        val templates = if (isTurkish) character.templatesTr else character.templatesEn
        if (memory != null && memory.visits > 0 && lastRecipeName != null) {
            return if (isTurkish) {
                "Geçen seferki $lastRecipeName harikaydı! Bugün bir $recipeName alabilir miyim?"
            } else {
                "That $lastRecipeName last time was wonderful! Could I get a $recipeName today?"
            }
        }
        val idx = (memory?.visits ?: 0) % templates.size
        return templates[idx].replace("{recipe}", recipeName)
    }

    fun presetReplies(isTurkish: Boolean): List<Pair<String, Int>> {
        return if (isTurkish) {
            listOf(
                "Hemen taze hazırlıyorum!" to 4,
                "Seni tekrar görmek güzel!" to 5,
                "Bugün tarladan yeni geldi." to 4
            )
        } else {
            listOf(
                "Coming right up, fresh!" to 4,
                "So good to see you again!" to 5,
                "Picked fresh from the farm!" to 4
            )
        }
    }

    fun replyToCustomer(tableIndex: Int, replyIndex: Int, isTurkish: Boolean): ActionResult {
        val order = state.cafeOrders.firstOrNull { it.tableIndex == tableIndex }
            ?: return ActionResult(false, "No customer at table", "Masada müşteri yok")
        if (order.replied) {
            return ActionResult(false, "Already chatted", "Zaten sohbet edildi")
        }
        val replies = presetReplies(isTurkish)
        val picked = replies.getOrElse(replyIndex) { replies.first() }
        order.replied = true
        order.replyBonusCoins = picked.second
        return ActionResult(
            true,
            "Warm chat! +${picked.second} tip bonus",
            "Sıcak sohbet! +${picked.second} bahşiş bonusu"
        )
    }

    fun serveOrder(tableIndex: Int, nowMs: Long, isTurkish: Boolean): ServeResult {
        val order = state.cafeOrders.firstOrNull { it.tableIndex == tableIndex }
            ?: return ServeResult(false, messageEn = "No customer at table", messageTr = "Masada müşteri yok")
        val recipeId = runCatching { RecipeId.valueOf(order.recipeId) }.getOrNull()
            ?: return ServeResult(false, messageEn = "Invalid recipe", messageTr = "Geçersiz tarif")
        val recipe = EconomyCatalog.recipe(recipeId)

        if (recipeCount(recipeId) < 1) {
            return ServeResult(
                false,
                messageEn = "Cook ${recipe.nameEn} in the Kitchen first!",
                messageTr = "Önce Mutfakta ${recipe.nameTr} pişir!"
            )
        }

        // Consume dish
        state.recipesInventory[recipeId.name] = (recipeCount(recipeId) - 1).coerceAtLeast(0)

        // Price + bonuses
        val seasonal = isSeasonal(recipeId, nowMs)
        var baseCoins = recipe.sellCoins
        if (seasonal) {
            baseCoins = (baseCoins * EconomyCatalog.SEASONAL_BONUS_MULTIPLIER).toInt()
        }
        if (state.activeMenu.contains(recipeId.name)) {
            baseCoins = (baseCoins * 1.10f).toInt()
        }

        // Cozy tip: waiting never drives customer away, only gently lowers tip
        val waitedMinutes = ((nowMs - order.arrivedAtMs).coerceAtLeast(0L) / 60_000L).toInt()
        val waitFactor = (1.0f - (waitedMinutes / 15f) * 0.4f).coerceIn(0.4f, 1.0f)
        val repTip = ((state.reputation / 20f) + (state.decorScore * 0.5f)) * waitFactor
        val tipCoins = (repTip.toInt() + order.replyBonusCoins).coerceAtLeast(1)
        val totalCoins = baseCoins + tipCoins

        state.coins += totalCoins
        state.totalOrdersServed += 1

        // Update reputation (rolling last 20 customers)
        val satisfaction = (72 + (if (order.replied) 12 else 0) + (state.decorScore * 2) - (waitedMinutes * 2))
            .coerceIn(40, 100)
        state.recentSatisfactions.add(satisfaction)
        while (state.recentSatisfactions.size > 20) {
            state.recentSatisfactions.removeAt(0)
        }
        state.reputation = state.recentSatisfactions.average().toInt().coerceIn(0, 100)

        // Update character memory
        val charId = runCatching { CharacterId.valueOf(order.characterId) }.getOrNull()
        if (charId != null) {
            val mem = state.customerMemory.getOrPut(charId.name) { CustomerMemory() }
            mem.visits += 1
            mem.relationshipLevel = 1 + (mem.visits / 3)
            mem.lastOrders.add(recipeId.name)
            while (mem.lastOrders.size > 3) {
                mem.lastOrders.removeAt(0)
            }
            mem.favoriteRecipeId = recipeId.name
            mem.oneLineMemory = if (isTurkish) {
                "${mem.visits}. ziyaretinde ${recipe.nameTr} çok beğendi."
            } else {
                "Loved the ${recipe.nameEn} on visit #${mem.visits}."
            }
        }

        // Remove served order and level up
        state.cafeOrders.remove(order)
        val leveledUp = addXp(XP_SERVE)
        advanceTutorialIfAt(2)

        // Spawn next customer so cafe stays lively
        spawnCustomersIfNeeded(nowMs + 1000L, isTurkish)

        return ServeResult(
            ok = true,
            baseCoins = baseCoins,
            tipCoins = tipCoins,
            totalCoins = totalCoins,
            xpGained = XP_SERVE,
            leveledUp = leveledUp,
            seasonalBonusApplied = seasonal,
            characterId = charId,
            messageEn = "Served ${recipe.nameEn}! +$totalCoins coins (+$tipCoins tip)",
            messageTr = "${recipe.nameTr} servis edildi! +$totalCoins altın (+$tipCoins bahşiş)"
        )
    }

    // --- Investments (Shared Treasury) ---

    fun availableUpgrades(): List<UpgradeDef> {
        val nextPlotCost = when (state.farmPlots.size) {
            4 -> 80
            5 -> 140
            6 -> 220
            else -> 320
        }
        val nextWaterCost = when (state.wateringLevel) {
            1 -> 90
            2 -> 180
            else -> 300
        }
        val storageSteps = ((state.storageCapacity - 24) / 10).coerceAtLeast(0)
        val nextStorageCost = 70 + storageSteps * 70
        val nextTableCost = if (state.cafeTables == 2) 120 else 260

        return listOf(
            UpgradeDef(
                id = UpgradeId.FARM_PLOT,
                category = "FARM",
                nameEn = "New Farm Plot (${state.farmPlots.size}/$MAX_FARM_PLOTS)",
                nameTr = "Yeni Tarla Parseli (${state.farmPlots.size}/$MAX_FARM_PLOTS)",
                descEn = "Add +1 soil plot for more crops",
                descTr = "Daha fazla ürün için +1 parsel ekle",
                costCoins = nextPlotCost,
                minStar = 1,
                maxed = state.farmPlots.size >= MAX_FARM_PLOTS
            ),
            UpgradeDef(
                id = UpgradeId.WATERING_CAN,
                category = "FARM",
                nameEn = "Watering Upgrade (Lv.${state.wateringLevel}/$MAX_WATERING_LEVEL)",
                nameTr = "Sulama Yükseltmesi (Sv.${state.wateringLevel}/$MAX_WATERING_LEVEL)",
                descEn = "Crops grow 12% faster per level",
                descTr = "Seviye başına büyüme %12 hızlanır",
                costCoins = nextWaterCost,
                minStar = 1,
                maxed = state.wateringLevel >= MAX_WATERING_LEVEL
            ),
            UpgradeDef(
                id = UpgradeId.STORAGE_EXPANSION,
                category = "FARM",
                nameEn = "Expand Storage (${state.storageCapacity})",
                nameTr = "Depoyu Büyüt (${state.storageCapacity})",
                descEn = "+10 storage capacity for crops & dishes",
                descTr = "Ürün ve tarifler için +10 depo kapasitesi",
                costCoins = nextStorageCost,
                minStar = 1,
                maxed = state.storageCapacity >= 84
            ),
            UpgradeDef(
                id = UpgradeId.CAFE_TABLE,
                category = "CAFE",
                nameEn = "New Cafe Table (${state.cafeTables}/$MAX_CAFE_TABLES)",
                nameTr = "Yeni Kafe Masası (${state.cafeTables}/$MAX_CAFE_TABLES)",
                descEn = "Serve more customers at once",
                descTr = "Aynı anda daha fazla müşteriye servis yap",
                costCoins = nextTableCost,
                minStar = if (state.cafeTables >= 3) 3 else 1,
                maxed = state.cafeTables >= MAX_CAFE_TABLES
            ),
            UpgradeDef(
                id = UpgradeId.DECOR_HERB_SHELF,
                category = "CAFE",
                nameEn = "Decor: Herb Shelf",
                nameTr = "Dekor: Taze Bitki Rafı",
                descEn = "+2 Decor score (higher tips & rep)",
                descTr = "+2 Dekor puanı (daha yüksek bahşiş)",
                costCoins = 65,
                minStar = 1,
                purchased = UpgradeId.DECOR_HERB_SHELF.name in state.unlockedDecor
            ),
            UpgradeDef(
                id = UpgradeId.DECOR_FAIRY_LIGHTS,
                category = "CAFE",
                nameEn = "Decor: Warm Fairy Lights",
                nameTr = "Dekor: Sıcak Peri Işıkları",
                descEn = "+3 Decor score (cozy ambiance)",
                descTr = "+3 Dekor puanı (sıcak atmosfer)",
                costCoins = 110,
                minStar = 2,
                purchased = UpgradeId.DECOR_FAIRY_LIGHTS.name in state.unlockedDecor
            ),
            UpgradeDef(
                id = UpgradeId.DECOR_WINDOW_BENCH,
                category = "CAFE",
                nameEn = "Decor: Sunny Window Bench",
                nameTr = "Dekor: Pencere Kenarı Sedir",
                descEn = "+4 Decor score",
                descTr = "+4 Dekor puanı",
                costCoins = 175,
                minStar = 3,
                purchased = UpgradeId.DECOR_WINDOW_BENCH.name in state.unlockedDecor
            ),
            UpgradeDef(
                id = UpgradeId.DECOR_COFFEE_ART,
                category = "CAFE",
                nameEn = "Decor: Vintage Coffee Poster",
                nameTr = "Dekor: Nostaljik Kahve Posteri",
                descEn = "+5 Decor score",
                descTr = "+5 Dekor puanı",
                costCoins = 240,
                minStar = 4,
                purchased = UpgradeId.DECOR_COFFEE_ART.name in state.unlockedDecor
            )
        )
    }

    fun purchaseUpgrade(upgradeId: UpgradeId): ActionResult {
        val def = availableUpgrades().firstOrNull { it.id == upgradeId }
            ?: return ActionResult(false, "Unknown upgrade", "Bilinmeyen yükseltme")
        if (def.purchased || def.maxed) {
            return ActionResult(false, "Already owned / maxed", "Zaten alındı / son seviye")
        }
        if (state.starLevel < def.minStar) {
            return ActionResult(
                false,
                "Requires Star ${def.minStar}",
                "${def.minStar}. Yıldız gerekli"
            )
        }
        if (state.coins < def.costCoins) {
            return ActionResult(
                false,
                "Need ${def.costCoins} coins",
                "${def.costCoins} altın gerekli"
            )
        }
        state.coins -= def.costCoins
        when (upgradeId) {
            UpgradeId.FARM_PLOT -> state.farmPlots.add(FarmPlot(index = state.farmPlots.size))
            UpgradeId.WATERING_CAN -> state.wateringLevel += 1
            UpgradeId.STORAGE_EXPANSION -> state.storageCapacity += 10
            UpgradeId.CAFE_TABLE -> state.cafeTables += 1
            UpgradeId.DECOR_HERB_SHELF -> {
                state.unlockedDecor.add(upgradeId.name)
                state.decorScore += 2
            }
            UpgradeId.DECOR_FAIRY_LIGHTS -> {
                state.unlockedDecor.add(upgradeId.name)
                state.decorScore += 3
            }
            UpgradeId.DECOR_WINDOW_BENCH -> {
                state.unlockedDecor.add(upgradeId.name)
                state.decorScore += 4
            }
            UpgradeId.DECOR_COFFEE_ART -> {
                state.unlockedDecor.add(upgradeId.name)
                state.decorScore += 5
            }
        }
        val completedTutorial = advanceTutorialIfAt(3)
        return ActionResult(
            true,
            if (completedTutorial) "Purchased ${def.nameEn}! Tutorial complete (+${TUTORIAL_REWARD_COINS}c, +${TUTORIAL_REWARD_GEMS}g)" else "Purchased ${def.nameEn}!",
            if (completedTutorial) "${def.nameTr} alındı! Öğretici tamamlandı (+${TUTORIAL_REWARD_COINS} altın, +${TUTORIAL_REWARD_GEMS} elmas)" else "${def.nameTr} alındı!"
        )
    }

    // --- Tutorial & Cafe Decor Placement ---

    fun isTutorialActive(): Boolean = state.tutorialStep < GameState.TUTORIAL_DONE

    /**
     * Advances tutorial when the player completes the expected step.
     * Returns true if the tutorial just finished and granted the completion bonus.
     */
    fun advanceTutorialIfAt(expectedStep: Int): Boolean {
        if (state.tutorialStep != expectedStep) return false
        state.tutorialStep += 1
        if (state.tutorialStep >= GameState.TUTORIAL_DONE) {
            state.coins += TUTORIAL_REWARD_COINS
            state.gems += TUTORIAL_REWARD_GEMS
            return true
        }
        return false
    }

    fun skipTutorial() {
        state.tutorialStep = GameState.TUTORIAL_DONE
    }

    fun placeDecorInSlot(slotIndex: Int, decorId: UpgradeId?): ActionResult {
        if (slotIndex !in 0 until MAX_DECOR_SLOTS) {
            return ActionResult(false, "Invalid decor slot", "Geçersiz dekor alanı")
        }
        val key = slotIndex.toString()
        if (decorId == null) {
            state.decorPlacements.remove(key)
            return ActionResult(true, "Cleared decor slot ${slotIndex + 1}", "Dekor alanı ${slotIndex + 1} temizlendi")
        }
        if (decorId.name !in state.unlockedDecor) {
            return ActionResult(false, "Buy this decor in Invest first", "Önce Yatırım sekmesinden bu dekoru al")
        }
        // Remove from any previous slot so each decor sits in one spot
        val prevKeys = state.decorPlacements.filterValues { it == decorId.name }.keys.toList()
        prevKeys.forEach { state.decorPlacements.remove(it) }
        state.decorPlacements[key] = decorId.name
        return ActionResult(true, "Placed decor in spot ${slotIndex + 1}!", "Dekor ${slotIndex + 1}. alana yerleştirildi!")
    }

    // --- Offline Summary & Daily Gem Cap ---

    fun calculateOfflineSummary(nowMs: Long): OfflineSummary? {
        if (state.lastSavedEpochMs <= 0L) return null
        val elapsedMs = (nowMs - state.lastSavedEpochMs).coerceAtLeast(0L)
        val rawMinutes = (elapsedMs / 60_000L).toInt()
        if (rawMinutes < MIN_OFFLINE_MINUTES) return null

        val cappedMinutes = rawMinutes.coerceAtMost(EconomyCatalog.MAX_OFFLINE_HOURS * 60)
        val customers = (cappedMinutes / 20).coerceAtLeast(1) * state.cafeTables
        val avgCoinPerCustomer = 12 + state.starLevel * 4 + (state.reputation / 15) + state.decorScore
        val baseCoins = customers * avgCoinPerCustomer

        val featured = CharacterCatalog.characters[(cappedMinutes + state.totalOrdersServed) % CharacterCatalog.characters.size]
        return OfflineSummary(
            elapsedMinutes = cappedMinutes,
            customersServed = customers,
            baseCoinsEarned = baseCoins,
            featuredCharacterId = featured.id,
            noteEn = "${featured.nameEn} stopped by while you were away!",
            noteTr = "Sen yokken ${featured.nameTr} kafeye uğradı!"
        )
    }

    fun claimOfflineSummary(summary: OfflineSummary, doubledByAd: Boolean): Int {
        val payout = if (doubledByAd) summary.baseCoinsEarned * 2 else summary.baseCoinsEarned
        state.coins += payout
        return payout
    }

    fun claimDailyRewardedGem(nowMs: Long): ActionResult {
        val currentDay = nowMs / (24L * 60 * 60 * 1000)
        if (state.lastGemResetDay != currentDay) {
            state.lastGemResetDay = currentDay
            state.dailyFreeGemsClaimed = 0
        }
        if (state.dailyFreeGemsClaimed >= EconomyCatalog.MAX_DAILY_FREE_GEMS) {
            return ActionResult(
                false,
                "Daily free gem limit reached (${EconomyCatalog.MAX_DAILY_FREE_GEMS}/day)",
                "Günlük ücretsiz elmas limitine ulaşıldı (${EconomyCatalog.MAX_DAILY_FREE_GEMS}/gün)"
            )
        }
        state.dailyFreeGemsClaimed += 1
        state.gems += 1
        return ActionResult(
            true,
            "+1 Gem earned! (${state.dailyFreeGemsClaimed}/${EconomyCatalog.MAX_DAILY_FREE_GEMS} today)",
            "+1 Elmas kazanıldı! (Bugün ${state.dailyFreeGemsClaimed}/${EconomyCatalog.MAX_DAILY_FREE_GEMS})"
        )
    }
}
