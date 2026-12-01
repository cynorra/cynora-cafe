package com.tarlakafe.game.screen

import com.badlogic.gdx.Gdx
import com.badlogic.gdx.ScreenAdapter
import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.g2d.BitmapFont
import com.badlogic.gdx.scenes.scene2d.Actor
import com.badlogic.gdx.scenes.scene2d.Stage
import com.badlogic.gdx.scenes.scene2d.ui.Image
import com.badlogic.gdx.scenes.scene2d.ui.Label
import com.badlogic.gdx.scenes.scene2d.ui.ScrollPane
import com.badlogic.gdx.scenes.scene2d.ui.Table
import com.badlogic.gdx.scenes.scene2d.ui.TextButton
import com.badlogic.gdx.scenes.scene2d.utils.ChangeListener
import com.badlogic.gdx.utils.Align
import com.badlogic.gdx.utils.ScreenUtils
import com.badlogic.gdx.utils.viewport.ExtendViewport
import com.tarlakafe.game.TarlaKafeGame
import com.tarlakafe.game.model.CafeOrder
import com.tarlakafe.game.model.CharacterCatalog
import com.tarlakafe.game.model.CharacterId
import com.tarlakafe.game.model.CropId
import com.tarlakafe.game.model.EconomyCatalog
import com.tarlakafe.game.model.GameEngine
import com.tarlakafe.game.model.GameState
import com.tarlakafe.game.model.RecipeId
import com.tarlakafe.game.model.UpgradeId

/**
 * Vertical Slice (Gate 2+) main screen with 5 playable tabs:
 * Farm -> Kitchen -> Cafe (Remembering Customers) -> Invest -> Regulars Notebook.
 * Includes Nunito Turkish fonts, flat pastel icons, squash/particle/steam micro-animations,
 * and hybrid AI milestone dialogue enrichment.
 */
class HomeScreen(private val game: TarlaKafeGame) : ScreenAdapter() {

    enum class Tab { FARM, KITCHEN, CAFE, INVEST, NOTEBOOK }

    private val stage = Stage(ExtendViewport(480f, 820f))
    private val palette = UiPalette()
    private val fonts = FontManager()
    private val icons = IconFactory(palette)
    private val effects = CozyEffectsOverlay(palette, fonts.bodyFont)

    private val smallFont: BitmapFont get() = fonts.smallFont
    private val bodyFont: BitmapFont get() = fonts.bodyFont
    private val titleFont: BitmapFont get() = fonts.titleFont

    private var activeTab: Tab = Tab.CAFE
    private var selectedSeed: CropId = CropId.WHEAT
    private var statusMessage: String = ""
    private var timerAccum: Float = 0f
    private var settingsOpen: Boolean = false
    private var decorModeOpen: Boolean = false
    private val aiRequestedOrders = mutableSetOf<String>()

    private lateinit var hudLabel: Label
    private lateinit var statusLabel: Label
    private lateinit var contentTable: Table
    private lateinit var navBar: Table

    override fun show() {
        Gdx.input.inputProcessor = stage
        statusMessage = game.strings.statusReady
        buildShell()
        rebuildTabContent()
    }

    private fun buildShell() {
        stage.clear()
        val s = game.strings

        val root = Table().apply {
            setFillParent(true)
            pad(12f)
        }

        // Top HUD card
        val headerCard = Table().apply {
            background = palette.roundedCard(palette.warmSurface)
            pad(10f)
        }
        val titleRow = Table()
        val titleCol = Table()
        val titleLabel = Label(s.appTitle, Label.LabelStyle(titleFont, palette.espressoText))
        val taglineLabel = Label(s.tagline, Label.LabelStyle(smallFont, palette.softBrown))
        titleCol.add(titleLabel).left().row()
        titleCol.add(taglineLabel).left().padTop(2f)

        val settingsBtn = createButton(if (settingsOpen) s.closeBtn else s.settingsBtn, palette.milkWhite, smallFont) {
            settingsOpen = !settingsOpen
            buildShell()
            rebuildTabContent()
        }
        titleRow.add(titleCol).expandX().left()
        titleRow.add(settingsBtn).height(36f).padLeft(8f)

        hudLabel = Label("", Label.LabelStyle(smallFont, palette.espressoText)).apply {
            setAlignment(Align.center)
            wrap = true
        }
        headerCard.add(titleRow).growX().row()
        headerCard.add(hudLabel).growX().padTop(6f).row()

        // Status feedback bar
        statusLabel = Label(statusMessage, Label.LabelStyle(smallFont, palette.leafDark)).apply {
            setAlignment(Align.center)
            wrap = true
        }

        // Scrollable main content
        contentTable = Table().apply {
            top()
            pad(4f)
        }
        val scrollPane = ScrollPane(contentTable).apply {
            setFadeScrollBars(false)
            setScrollingDisabled(true, false)
        }

        // Bottom 5-tab navigation bar
        navBar = Table().apply {
            background = palette.roundedCard(palette.warmSurface)
            pad(6f)
        }
        rebuildNavBar()

        root.add(headerCard).growX().row()
        root.add(statusLabel).growX().padTop(6f).padBottom(4f).row()
        root.add(scrollPane).grow().row()
        root.add(navBar).growX().padTop(6f)

        stage.addActor(root)
        stage.addActor(effects)
        refreshHud()
    }

    private fun rebuildNavBar() {
        navBar.clearChildren()
        val s = game.strings
        val tabs = listOf(
            Tab.FARM to s.tabFarm,
            Tab.KITCHEN to s.tabKitchen,
            Tab.CAFE to s.tabCafe,
            Tab.INVEST to s.tabInvest,
            Tab.NOTEBOOK to s.tabNotebook
        )
        tabs.forEach { (tab, label) ->
            val bg = if (!settingsOpen && tab == activeTab) palette.wheatGold else palette.milkWhite
            val btn = createButton(label, bg, smallFont) {
                val wasSettings = settingsOpen
                settingsOpen = false
                activeTab = tab
                if (wasSettings) {
                    buildShell()
                } else {
                    rebuildNavBar()
                }
                rebuildTabContent()
            }
            navBar.add(btn).growX().height(46f).pad(2f)
        }
    }

    private fun refreshHud() {
        val st = game.state
        val eng = game.engine
        val s = game.strings
        hudLabel.setText(
            "${s.coinsLabel(st.coins)}  |  ${s.gemsLabel(st.gems)}  |  ${s.storageLabel(eng.totalStoredItems(), st.storageCapacity)}\n" +
                "${s.starLabel(st.starLevel, st.xp, eng.xpToNextStar())}  |  ${s.repLabel(st.reputation)}"
        )
        statusLabel.setText(statusMessage)
    }

    private fun setStatus(msg: String) {
        statusMessage = msg
        refreshHud()
    }

    private fun rebuildTabContent() {
        contentTable.clearChildren()

        if (settingsOpen) {
            buildSettingsView()
            effects.steamEnabled = false
            refreshHud()
            return
        }

        // Show Offline Summary card at top if pending
        val offline = game.pendingOfflineSummary
        if (offline != null) {
            contentTable.add(buildOfflineSummaryCard(offline)).growX().padBottom(10f).row()
        }

        // Show Onboarding Tutorial Banner while active
        if (game.engine.isTutorialActive()) {
            contentTable.add(buildTutorialBanner()).growX().padBottom(10f).row()
        }

        when (activeTab) {
            Tab.FARM -> buildFarmTab()
            Tab.KITCHEN -> buildKitchenTab()
            Tab.CAFE -> buildCafeTab()
            Tab.INVEST -> buildInvestTab()
            Tab.NOTEBOOK -> buildNotebookTab()
        }
        effects.steamEnabled = (activeTab == Tab.CAFE)
        effects.steamOriginX = 48f
        effects.steamOriginY = stage.viewport.worldHeight - 285f
        refreshHud()
    }

    private fun buildTutorialBanner(): Table {
        val s = game.strings
        val step = game.state.tutorialStep
        val card = Table().apply {
            background = palette.roundedCard(palette.skyPastel)
            pad(10f)
        }
        card.add(Label(s.tutorialPrompt(step), Label.LabelStyle(smallFont, palette.espressoText)).apply { wrap = true })
            .growX().left().row()

        val row = Table()
        row.add(createButton(s.tutorialGoBtn, palette.meadowGreen, smallFont) {
            activeTab = when (step) {
                0 -> Tab.FARM
                1 -> Tab.KITCHEN
                2 -> Tab.CAFE
                else -> Tab.INVEST
            }
            rebuildNavBar()
            rebuildTabContent()
        }).growX().height(34f).padRight(6f)

        row.add(createButton(s.tutorialSkipBtn, palette.milkWhite, smallFont) {
            game.engine.skipTutorial()
            game.persistState()
            rebuildTabContent()
        }).width(90f).height(34f)

        card.add(row).growX().padTop(6f)
        return card
    }

    private fun buildSettingsView() {
        val s = game.strings
        val st = game.state

        val card = Table().apply {
            background = palette.roundedCard(palette.milkWhite)
            pad(14f)
        }
        card.add(Label(s.settingsTitle, Label.LabelStyle(titleFont, palette.espressoText))).left().padBottom(10f).row()

        fun addToggleRow(labelText: String, enabled: Boolean, onToggle: () -> Unit) {
            val r = Table()
            r.add(Label(labelText, Label.LabelStyle(bodyFont, palette.espressoText))).expandX().left()
            val btnText = if (enabled) (if (s.isTurkish) "Açık" else "ON") else (if (s.isTurkish) "Kapalı" else "OFF")
            val btnColor = if (enabled) palette.meadowGreen else palette.warmSurface
            r.add(createButton(btnText, btnColor, smallFont) {
                onToggle()
                game.persistState()
                rebuildTabContent()
            }).width(96f).height(38f)
            card.add(r).growX().padBottom(8f).row()
        }

        addToggleRow(s.soundLabel, st.soundEnabled) { st.soundEnabled = !st.soundEnabled }
        addToggleRow(s.musicLabel, st.musicEnabled) { st.musicEnabled = !st.musicEnabled }
        addToggleRow(s.notifLabel, st.notificationsEnabled) { st.notificationsEnabled = !st.notificationsEnabled }

        // Language switch row (Auto / TR / EN)
        val langRow = Table()
        langRow.add(Label(s.langLabel, Label.LabelStyle(smallFont, palette.espressoText)).apply { wrap = true }).growX().left().padRight(8f)
        val langCycle = when (st.languageOverride) {
            "tr" -> "TR"
            "en" -> "EN"
            else -> "AUTO"
        }
        langRow.add(createButton(langCycle, palette.skyPastel, smallFont) {
            st.languageOverride = when (st.languageOverride) {
                "" -> "tr"
                "tr" -> "en"
                else -> ""
            }
            game.refreshLocale()
            game.persistState()
            buildShell()
            rebuildTabContent()
        }).width(96f).height(38f)
        card.add(langRow).growX().padBottom(12f).row()

        // Privacy note
        card.add(Label(s.privacyNote, Label.LabelStyle(smallFont, palette.softBrown)).apply { wrap = true })
            .growX().left().padTop(4f).padBottom(10f).row()

        // Close button
        card.add(createButton(s.closeBtn, palette.wheatGold, bodyFont) {
            settingsOpen = false
            buildShell()
            rebuildTabContent()
        }).growX().height(44f)

        contentTable.add(card).growX().padBottom(10f).row()
    }

    private fun buildOfflineSummaryCard(summary: com.tarlakafe.game.model.OfflineSummary): Table {
        val s = game.strings
        val card = Table().apply {
            background = palette.roundedCard(palette.wheatGold)
            pad(12f)
        }
        val note = if (s.isTurkish) summary.noteTr else summary.noteEn
        val detail = if (s.isTurkish) {
            "${summary.elapsedMinutes} dk yoktun · ${summary.customersServed} müşteri · +${summary.baseCoinsEarned} altın"
        } else {
            "Away ${summary.elapsedMinutes}m · ${summary.customersServed} guests · +${summary.baseCoinsEarned} coins"
        }
        card.add(Label(s.welcomeBackTitle, Label.LabelStyle(bodyFont, palette.espressoText))).left().row()
        card.add(Label(detail, Label.LabelStyle(smallFont, palette.espressoText)).apply { wrap = true }).growX().padTop(4f).row()
        card.add(Label("\"$note\"", Label.LabelStyle(smallFont, palette.softBrown)).apply { wrap = true }).growX().padTop(4f).row()

        val btnRow = Table()
        btnRow.add(createButton(s.claimCoinsBtn, palette.meadowGreen, smallFont) {
            val earned = game.engine.claimOfflineSummary(summary, doubledByAd = false)
            game.pendingOfflineSummary = null
            game.persistState()
            setStatus(if (s.isTurkish) "+$earned altın kasaya eklendi!" else "Collected +$earned coins!")
            rebuildTabContent()
        }).growX().height(40f).padRight(6f)

        btnRow.add(createButton(s.claimDoubleAdBtn, palette.gemLavender, smallFont) {
            game.platform.showRewardedAd(
                placement = "offline_double",
                onRewardEarned = {
                    Gdx.app.postRunnable {
                        val earned = game.engine.claimOfflineSummary(summary, doubledByAd = true)
                        game.pendingOfflineSummary = null
                        game.persistState()
                        game.platform.logAnalyticsEvent("rewarded_ad", mapOf("placement" to "offline_double"))
                        setStatus(if (s.isTurkish) "2x Reklam ödülü: +$earned altın!" else "2x Ad reward: +$earned coins!")
                        rebuildTabContent()
                    }
                },
                onUnavailable = { reason ->
                    Gdx.app.postRunnable { setStatus("AdMob: $reason") }
                }
            )
        }).growX().height(40f)

        card.add(btnRow).growX().padTop(8f)
        return card
    }

    // --- 1. FARM TAB ---

    private fun buildFarmTab() {
        val s = game.strings
        val eng = game.engine
        val nowMs = System.currentTimeMillis()

        // Crop storage strip
        val invCard = Table().apply {
            background = palette.roundedCard(palette.milkWhite)
            pad(8f)
        }
        val invText = EconomyCatalog.crops
            .filter { it.unlockStar <= game.state.starLevel || eng.cropCount(it.id) > 0 }
            .joinToString("  ·  ") { "${s.cropName(it)}: ${eng.cropCount(it.id)}" }
        invCard.add(Label(invText, Label.LabelStyle(smallFont, palette.espressoText)).apply {
            wrap = true
            setAlignment(Align.center)
        }).growX()
        contentTable.add(invCard).growX().padBottom(8f).row()

        // Seed selector
        val seedCard = Table().apply {
            background = palette.roundedCard(palette.warmSurface)
            pad(8f)
        }
        seedCard.add(Label(s.selectSeedLabel, Label.LabelStyle(smallFont, palette.softBrown))).left().colspan(3).padBottom(6f).row()
        EconomyCatalog.crops.forEachIndexed { idx, crop ->
            val unlocked = crop.unlockStar <= game.state.starLevel
            val seedCost = GameEngine.seedCostCoins(crop.id)
            val label = if (unlocked) {
                "${s.cropName(crop)}\n${seedCost}c · ${s.formatDuration(eng.effectiveGrowDurationMs(crop.id))}"
            } else {
                val lockLabel = if (s.isTurkish) "Yıldız ${crop.unlockStar}" else "Star ${crop.unlockStar}"
                "${s.cropName(crop)}\n$lockLabel"
            }
            val bg = when {
                !unlocked -> palette.creamBg
                selectedSeed == crop.id -> palette.meadowGreen
                else -> palette.milkWhite
            }
            val btn = createButton(label, bg, smallFont) {
                if (unlocked) {
                    selectedSeed = crop.id
                    rebuildTabContent()
                } else {
                    setStatus(if (s.isTurkish) "${s.cropName(crop)} ${crop.unlockStar}. Yıldızda açılır" else "${s.cropName(crop)} unlocks at Star ${crop.unlockStar}")
                }
            }
            seedCard.add(btn).growX().height(54f).pad(3f)
            if ((idx + 1) % 3 == 0) seedCard.row()
        }
        contentTable.add(seedCard).growX().padBottom(10f).row()

        // Farm plots
        game.state.farmPlots.forEachIndexed { idx, plot ->
            val plotCard = Table().apply {
                val bg = when {
                    plot.isEmpty() -> palette.milkWhite
                    plot.isReady(nowMs) -> palette.meadowGreen
                    else -> palette.warmSurface
                }
                background = palette.roundedCard(bg)
                pad(10f)
            }

            if (plot.isEmpty()) {
                val btn = createButton("#${idx + 1}  ${s.plotEmpty} (${s.cropName(EconomyCatalog.crop(selectedSeed))})", palette.milkWhite, smallFont) {
                    val res = eng.plantCrop(idx, selectedSeed, System.currentTimeMillis())
                    game.persistState()
                    setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                    rebuildTabContent()
                }
                plotCard.add(btn).growX().height(48f)
            } else {
                val cropDef = EconomyCatalog.crop(CropId.valueOf(plot.cropId))
                val remMs = plot.remainingMs(nowMs)
                if (remMs == 0L) {
                    val harvestRow = Table()
                    harvestRow.add(Image(icons.cropIcon(cropDef.id))).size(38f).padRight(8f)
                    val btn = createButton("#${idx + 1}  ${s.cropName(cropDef)} (+${cropDef.yieldPerHarvest}) - ${s.plotReady}", palette.meadowGreen, bodyFont) {
                        val res = eng.harvestPlot(idx, System.currentTimeMillis())
                        game.persistState()
                        val msg = if (s.isTurkish) res.messageTr else res.messageEn
                        setStatus(if (res.leveledUp) "$msg | ${s.levelUpBanner(game.state.starLevel)}" else msg)
                        if (res.ok) {
                            effects.spawnStarBurst(stage.viewport.worldWidth * 0.5f, stage.viewport.worldHeight * 0.55f, palette.meadowGreen)
                            effects.spawnFloatingToast("+${cropDef.yieldPerHarvest} ${s.cropName(cropDef)}", stage.viewport.worldWidth * 0.5f, stage.viewport.worldHeight * 0.58f, palette.leafDark)
                        }
                        if (res.leveledUp) {
                            game.platform.logAnalyticsEvent("level_up", mapOf("star" to game.state.starLevel.toString()))
                            effects.spawnStarBurst(stage.viewport.worldWidth * 0.5f, stage.viewport.worldHeight * 0.72f, palette.wheatGold, count = 16)
                        }
                        rebuildTabContent()
                    }
                    harvestRow.add(btn).growX().height(52f)
                    plotCard.add(harvestRow).growX()
                } else {
                    val title = "#${idx + 1}  ${s.cropName(cropDef)} · ${s.formatDuration(remMs)}" +
                        if (plot.watered) " (Watered)" else ""
                    val headerRow = Table()
                    headerRow.add(Image(icons.cropIcon(cropDef.id))).size(32f).padRight(8f)
                    headerRow.add(Label(title, Label.LabelStyle(bodyFont, palette.espressoText))).expandX().left()
                    plotCard.add(headerRow).growX().row()

                    val actions = Table()
                    if (!plot.watered) {
                        actions.add(createButton(s.waterBtn, palette.skyPastel, smallFont) {
                            val res = eng.waterPlot(idx, System.currentTimeMillis())
                            game.persistState()
                            setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                            rebuildTabContent()
                        }).growX().height(36f).padRight(4f)
                    }
                    actions.add(createButton(s.speedGemBtn, palette.gemLavender, smallFont) {
                        val res = eng.speedUpPlot(idx, useGem = true, nowMs = System.currentTimeMillis())
                        game.persistState()
                        setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                        rebuildTabContent()
                    }).growX().height(36f).padRight(4f)

                    actions.add(createButton(s.speedAdBtn, palette.wheatGold, smallFont) {
                        game.platform.showRewardedAd(
                            placement = "farm_speedup",
                            onRewardEarned = {
                                Gdx.app.postRunnable {
                                    val res = eng.speedUpPlot(idx, useGem = false, nowMs = System.currentTimeMillis())
                                    game.persistState()
                                    game.platform.logAnalyticsEvent("rewarded_ad", mapOf("placement" to "farm_speedup"))
                                    setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                                    rebuildTabContent()
                                }
                            },
                            onUnavailable = { reason ->
                                Gdx.app.postRunnable { setStatus("AdMob: $reason") }
                            }
                        )
                    }).growX().height(36f)
                    plotCard.add(actions).growX().padTop(6f)
                }
            }
            contentTable.add(plotCard).growX().padBottom(8f).row()
        }
    }

    // --- 2. KITCHEN TAB ---

    private fun buildKitchenTab() {
        val s = game.strings
        val eng = game.engine
        val nowMs = System.currentTimeMillis()
        val seasonalSet = eng.weeklySeasonalRecipes(nowMs)

        val menuHeader = Table().apply {
            background = palette.roundedCard(palette.warmSurface)
            pad(8f)
        }
        val activeNames = game.state.activeMenu.mapNotNull { id ->
            runCatching { EconomyCatalog.recipe(RecipeId.valueOf(id)) }.getOrNull()?.let { s.recipeName(it) }
        }.joinToString(", ")
        val headerText = if (s.isTurkish) {
            "Bugünün Menüsü (${game.state.activeMenu.size}/${game.state.menuSlots}): $activeNames"
        } else {
            "Today's Menu (${game.state.activeMenu.size}/${game.state.menuSlots}): $activeNames"
        }
        menuHeader.add(Label(headerText, Label.LabelStyle(smallFont, palette.espressoText)).apply { wrap = true }).growX()
        contentTable.add(menuHeader).growX().padBottom(8f).row()

        EconomyCatalog.recipes.forEach { recipe ->
            val unlocked = recipe.unlockStar <= game.state.starLevel
            val stock = eng.recipeCount(recipe.id)
            val isSeasonal = recipe.id in seasonalSet
            val onMenu = game.state.activeMenu.contains(recipe.id.name)
            val canCook = eng.canCook(recipe.id)

            val card = Table().apply {
                background = palette.roundedCard(if (unlocked) palette.milkWhite else palette.creamBg)
                pad(10f)
            }

            val badges = buildString {
                if (onMenu) append(" ${s.onMenuBadge}")
                if (isSeasonal) append(" [${s.seasonalBadge}]")
            }
            val title = "${s.recipeName(recipe)} (x$stock) · ${recipe.sellCoins}c$badges"
            card.add(Label(title, Label.LabelStyle(bodyFont, palette.espressoText)).apply { wrap = true }).growX().left().row()

            val ingParts = mutableListOf<String>()
            recipe.cropIngredients.forEach { (cropId, qty) ->
                val cDef = EconomyCatalog.crop(cropId)
                ingParts += "${s.cropName(cDef)} ${eng.cropCount(cropId)}/$qty"
            }
            recipe.recipeIngredients.forEach { (subId, qty) ->
                val rDef = EconomyCatalog.recipe(subId)
                ingParts += "${s.recipeName(rDef)} ${eng.recipeCount(subId)}/$qty"
            }
            val subText = if (unlocked) {
                ingParts.joinToString(" + ")
            } else {
                if (s.isTurkish) "Yıldız ${recipe.unlockStar}'de açılır" else "Unlocks at Star ${recipe.unlockStar}"
            }
            card.add(Label(subText, Label.LabelStyle(smallFont, palette.softBrown)).apply { wrap = true }).growX().left().padTop(3f).row()

            if (unlocked) {
                val btnRow = Table()
                val cookColor = if (canCook) palette.meadowGreen else palette.warmSurface
                btnRow.add(createButton(s.cookBtn, cookColor, smallFont) {
                    val res = eng.cookRecipe(recipe.id)
                    game.persistState()
                    val msg = if (s.isTurkish) res.messageTr else res.messageEn
                    setStatus(if (res.leveledUp) "$msg | ${s.levelUpBanner(game.state.starLevel)}" else msg)
                    if (res.ok) {
                        game.platform.logAnalyticsEvent("cook_recipe", mapOf("recipe" to recipe.id.name))
                    }
                    rebuildTabContent()
                }).growX().height(38f).padRight(6f)

                val menuBtnLabel = if (onMenu) s.removeMenuBtn else s.addMenuBtn
                val menuBtnColor = if (onMenu) palette.tomatoCoral else palette.skyPastel
                btnRow.add(createButton(menuBtnLabel, menuBtnColor, smallFont) {
                    val res = eng.toggleMenuRecipe(recipe.id)
                    game.persistState()
                    setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                    rebuildTabContent()
                }).growX().height(38f)

                card.add(btnRow).growX().padTop(6f)
            }

            contentTable.add(card).growX().padBottom(8f).row()
        }
    }

    // --- 3. CAFE TAB (REMEMBERING CUSTOMERS) ---

    private fun buildCafeTab() {
        val s = game.strings
        val eng = game.engine
        val nowMs = System.currentTimeMillis()
        eng.spawnCustomersIfNeeded(nowMs, s.isTurkish)

        // Shareable Cafe bar (2 clean rows so text never wraps 1-char-per-line)
        val topBar = Table().apply {
            background = palette.roundedCard(palette.warmSurface)
            pad(10f)
        }
        val cafeSummary = if (s.isTurkish) {
            "Masalar: ${game.state.cafeTables}  ·  Dekor: ${game.state.decorScore}  ·  Servis: ${game.state.totalOrdersServed}"
        } else {
            "Tables: ${game.state.cafeTables}  ·  Decor: ${game.state.decorScore}  ·  Served: ${game.state.totalOrdersServed}"
        }
        val summaryRow = Table()
        summaryRow.add(Image(icons.coffeeCupIcon())).size(32f).padRight(8f)
        summaryRow.add(Label(cafeSummary, Label.LabelStyle(smallFont, palette.espressoText)).apply { wrap = true }).growX().left()
        topBar.add(summaryRow).growX().row()

        val cafeActionRow = Table()
        cafeActionRow.add(createButton(s.decorModeBtn, if (decorModeOpen) palette.wheatGold else palette.milkWhite, smallFont) {
            decorModeOpen = !decorModeOpen
            rebuildTabContent()
        }).growX().height(36f).padRight(6f)
        cafeActionRow.add(createButton(s.shareCafeBtn, palette.strawberryPink, smallFont) {
            val body = if (s.isTurkish) {
                "Yıldız ${game.state.starLevel} kafemde ${game.state.totalOrdersServed} müşteri ağırladım! Müşterim beni hatırlıyor!"
            } else {
                "Served ${game.state.totalOrdersServed} guests at my Star ${game.state.starLevel} cafe! My customers remember me!"
            }
            val badges = listOf(
                "★ ${game.state.starLevel}",
                "${s.repLabel(game.state.reputation)}",
                "Decor ${game.state.decorScore}"
            )
            game.platform.shareImageCard(s.appTitle, s.tagline, body, badges)
            game.platform.logAnalyticsEvent("share_card", mapOf("type" to "cafe_png"))
            setStatus(if (s.isTurkish) "Kafe görsel kartı paylaşıma hazırlandı!" else "Cafe image card ready to share!")
        }).growX().height(36f)
        topBar.add(cafeActionRow).growX().padTop(8f)
        contentTable.add(topBar).growX().padBottom(8f).row()

        if (decorModeOpen) {
            contentTable.add(buildDecorPlacementCard()).growX().padBottom(10f).row()
        }

        // Active customer tables
        game.state.cafeOrders.forEach { order ->
            val charId = runCatching { CharacterId.valueOf(order.characterId) }.getOrNull() ?: return@forEach
            val cardDef = CharacterCatalog.characters.firstOrNull { it.id == charId } ?: return@forEach
            val recipeId = runCatching { RecipeId.valueOf(order.recipeId) }.getOrNull() ?: return@forEach
            val recipeDef = EconomyCatalog.recipe(recipeId)
            val memory = game.state.customerMemory[charId.name]
            val stock = eng.recipeCount(recipeId)

            val card = Table().apply {
                background = palette.roundedCard(palette.milkWhite)
                pad(12f)
            }

            val relText = if (memory != null && memory.visits > 0) {
                if (s.isTurkish) " · İlişki Sv.${memory.relationshipLevel} (${memory.visits} ziyaret)"
                else " · Bond Lv.${memory.relationshipLevel} (${memory.visits} visits)"
            } else {
                if (s.isTurkish) " · İlk Ziyaret!" else " · First Visit!"
            }
            val expression = when {
                order.replied -> CharacterExpression.HAPPY
                stock >= 1 -> CharacterExpression.CONTENT
                memory == null || memory.visits == 0 -> CharacterExpression.SURPRISED
                else -> CharacterExpression.THOUGHTFUL
            }
            val header = "${s.tableTitle(order.tableIndex)} — ${s.charName(cardDef)}$relText"
            val charHeaderRow = Table()
            charHeaderRow.add(Image(icons.characterAvatar(charId, expression))).size(44f).padRight(10f)
            charHeaderRow.add(Label(header, Label.LabelStyle(bodyFont, palette.espressoText)).apply { wrap = true }).growX().left()
            card.add(charHeaderRow).growX().row()

            maybeRequestMilestoneAiLine(order, cardDef, recipeDef, nowMs)

            card.add(Label("\"${order.dialogueLine}\"", Label.LabelStyle(smallFont, palette.softBrown)).apply { wrap = true })
                .growX().left().padTop(4f).row()

            val orderLine = if (s.isTurkish) {
                "Sipariş: ${s.recipeName(recipeDef)} (Stok: $stock)"
            } else {
                "Order: ${s.recipeName(recipeDef)} (In Stock: $stock)"
            }
            card.add(Label(orderLine, Label.LabelStyle(smallFont, palette.leafDark))).left().padTop(6f).row()

            // Preset warm replies (no free text!)
            if (!order.replied) {
                val replyTable = Table()
                eng.presetReplies(s.isTurkish).forEachIndexed { replyIdx, (replyText, bonus) ->
                    val btn = createButton("$replyText (+${bonus}c)", palette.creamBg, smallFont) {
                        val res = eng.replyToCustomer(order.tableIndex, replyIdx, s.isTurkish)
                        game.persistState()
                        setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                        rebuildTabContent()
                    }
                    replyTable.add(btn).growX().height(34f).padTop(4f).row()
                }
                card.add(replyTable).growX().padTop(4f).row()
            }

            // Serve & Share Quote buttons
            val actionRow = Table()
            val serveColor = if (stock >= 1) palette.meadowGreen else palette.warmSurface
            actionRow.add(createButton(s.serveBtn, serveColor, bodyFont) {
                val res = eng.serveOrder(order.tableIndex, System.currentTimeMillis(), s.isTurkish)
                game.persistState()
                val msg = if (s.isTurkish) res.messageTr else res.messageEn
                setStatus(if (res.leveledUp) "$msg | ${s.levelUpBanner(game.state.starLevel)}" else msg)
                if (res.ok) {
                    effects.spawnStarBurst(stage.viewport.worldWidth * 0.5f, stage.viewport.worldHeight * 0.55f, palette.wheatGold)
                    effects.spawnFloatingToast("+${res.totalCoins}c (+${res.tipCoins} tip)", stage.viewport.worldWidth * 0.5f, stage.viewport.worldHeight * 0.60f, palette.leafDark)
                    game.platform.logAnalyticsEvent("serve_customer", mapOf("character" to charId.name))
                    if (res.leveledUp) {
                        game.platform.logAnalyticsEvent("level_up", mapOf("star" to game.state.starLevel.toString()))
                        effects.spawnStarBurst(stage.viewport.worldWidth * 0.5f, stage.viewport.worldHeight * 0.72f, palette.strawberryPink, count = 16)
                    }
                }
                rebuildTabContent()
            }).growX().height(42f).padRight(6f)

            actionRow.add(createButton(s.shareQuoteBtn, palette.skyPastel, smallFont) {
                val badges = listOf(s.charName(cardDef), s.recipeName(recipeDef), "★ ${game.state.starLevel}")
                game.platform.shareImageCard(
                    title = s.charName(cardDef),
                    subtitle = s.tagline,
                    body = "\"${order.dialogueLine}\"",
                    badges = badges
                )
                game.platform.logAnalyticsEvent("share_card", mapOf("type" to "character_quote_png"))
                setStatus(if (s.isTurkish) "Karakter sözü kartı paylaşıldı!" else "Character quote card shared!")
            }).width(120f).height(42f)

            card.add(actionRow).growX().padTop(8f)
            contentTable.add(card).growX().padBottom(10f).row()
        }
    }

    private fun buildDecorPlacementCard(): Table {
        val s = game.strings
        val eng = game.engine
        val ownedDecor = game.state.unlockedDecor.mapNotNull { runCatching { UpgradeId.valueOf(it) }.getOrNull() }
        val allUpgrades = eng.availableUpgrades().associateBy { it.id }

        val card = Table().apply {
            background = palette.roundedCard(palette.warmSurface)
            pad(10f)
        }
        card.add(Label(s.decorModeTitle, Label.LabelStyle(bodyFont, palette.espressoText))).left().colspan(2).padBottom(6f).row()

        for (slot in 0 until GameEngine.MAX_DECOR_SLOTS) {
            val currentName = game.state.decorPlacements[slot.toString()]
            val currentId = currentName?.let { runCatching { UpgradeId.valueOf(it) }.getOrNull() }
            val currentLabel = currentId?.let { id ->
                allUpgrades[id]?.let { if (s.isTurkish) it.nameTr else it.nameEn }
            } ?: s.emptySlotLabel

            val btn = createButton("#${slot + 1}: $currentLabel", if (currentId != null) palette.meadowGreen else palette.milkWhite, smallFont) {
                if (ownedDecor.isEmpty()) {
                    setStatus(if (s.isTurkish) "Yatırım sekmesinden dekor satın al!" else "Buy decor in the Invest tab first!")
                } else {
                    val nextIdx = if (currentId == null) 0 else ownedDecor.indexOf(currentId) + 1
                    val nextDecor = if (nextIdx < ownedDecor.size) ownedDecor[nextIdx] else null
                    val res = eng.placeDecorInSlot(slot, nextDecor)
                    game.persistState()
                    setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                    rebuildTabContent()
                }
            }
            card.add(btn).growX().height(46f).pad(3f)
            if ((slot + 1) % 2 == 0) card.row()
        }
        return card
    }

    // --- 4. INVEST TAB (SHARED TREASURY) ---

    private fun buildInvestTab() {
        val s = game.strings
        val eng = game.engine
        val upgrades = eng.availableUpgrades()

        addSectionHeader(s.farmInvestmentsTitle)
        upgrades.filter { it.category == "FARM" }.forEach { up ->
            contentTable.add(buildUpgradeCard(up)).growX().padBottom(8f).row()
        }

        addSectionHeader(s.cafeInvestmentsTitle)
        upgrades.filter { it.category == "CAFE" }.forEach { up ->
            contentTable.add(buildUpgradeCard(up)).growX().padBottom(8f).row()
        }

        // Optional Rewarded Ad & Firebase Cloud Test strip
        val servicesCard = Table().apply {
            background = palette.roundedCard(palette.warmSurface)
            pad(10f)
        }
        val row = Table()
        row.add(createButton(s.freeGemAdBtn, palette.gemLavender, smallFont) {
            game.platform.showRewardedAd(
                placement = "daily_free_gem",
                onRewardEarned = {
                    Gdx.app.postRunnable {
                        val res = eng.claimDailyRewardedGem(System.currentTimeMillis())
                        game.persistState()
                        game.platform.logAnalyticsEvent("rewarded_ad", mapOf("placement" to "daily_free_gem"))
                        setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
                        rebuildTabContent()
                    }
                },
                onUnavailable = { reason ->
                    Gdx.app.postRunnable { setStatus("AdMob: $reason") }
                }
            )
        }).growX().height(40f).padRight(6f)

        row.add(createButton(s.cloudSyncBtn, palette.skyPastel, smallFont) {
            game.platform.testFirebaseConnection { ok, msg ->
                Gdx.app.postRunnable {
                    setStatus("Firebase (${if (ok) "OK" else "INFO"}): $msg")
                }
            }
        }).growX().height(40f)
        servicesCard.add(row).growX()
        contentTable.add(servicesCard).growX().padTop(4f).padBottom(8f).row()
    }

    private fun addSectionHeader(title: String) {
        contentTable.add(Label(title, Label.LabelStyle(bodyFont, palette.softBrown))).left().padTop(4f).padBottom(6f).row()
    }

    private fun buildUpgradeCard(up: com.tarlakafe.game.model.UpgradeDef): Table {
        val s = game.strings
        val card = Table().apply {
            background = palette.roundedCard(palette.milkWhite)
            pad(10f)
        }
        val name = if (s.isTurkish) up.nameTr else up.nameEn
        val desc = if (s.isTurkish) up.descTr else up.descEn

        val left = Table()
        left.add(Label(name, Label.LabelStyle(bodyFont, palette.espressoText)).apply { wrap = true }).growX().left().row()
        left.add(Label(desc, Label.LabelStyle(smallFont, palette.softBrown)).apply { wrap = true }).growX().left().padTop(2f)

        val btnLabel = when {
            up.purchased -> s.ownedLabel
            up.maxed -> s.maxedLabel
            game.state.starLevel < up.minStar -> if (s.isTurkish) "Yıldız ${up.minStar}" else "Star ${up.minStar}"
            else -> "${s.buyBtn} (${up.costCoins}c)"
        }
        val canAfford = !up.purchased && !up.maxed &&
            game.state.starLevel >= up.minStar &&
            game.state.coins >= up.costCoins
        val btnColor = when {
            up.purchased || up.maxed -> palette.creamBg
            canAfford -> palette.meadowGreen
            else -> palette.warmSurface
        }
        val buyBtn = createButton(btnLabel, btnColor, smallFont) {
            val wasTutorialActive = game.engine.isTutorialActive()
            val res = game.engine.purchaseUpgrade(up.id)
            game.persistState()
            if (wasTutorialActive && game.state.tutorialStep >= GameState.TUTORIAL_DONE) {
                game.platform.logAnalyticsEvent("tutorial_completed")
                effects.spawnStarBurst(stage.viewport.worldWidth * 0.5f, stage.viewport.worldHeight * 0.65f, palette.wheatGold, count = 16)
            }
            setStatus(if (s.isTurkish) res.messageTr else res.messageEn)
            rebuildTabContent()
        }

        card.add(left).growX().padRight(8f)
        card.add(buyBtn).width(120f).height(44f)
        return card
    }

    // --- 5. REGULARS NOTEBOOK TAB ---

    private fun buildNotebookTab() {
        val s = game.strings
        CharacterCatalog.characters.forEach { ch ->
            val mem = game.state.customerMemory[ch.id.name]
            val card = Table().apply {
                background = palette.roundedCard(palette.milkWhite)
                pad(12f)
            }
            val visits = mem?.visits ?: 0
            val bond = mem?.relationshipLevel ?: 1
            val header = "${s.charName(ch)}  ·  Lv.$bond ($visits)"
            val expr = if (visits > 0) CharacterExpression.HAPPY else CharacterExpression.THOUGHTFUL
            val headerRow = Table()
            headerRow.add(Image(icons.characterAvatar(ch.id, expr))).size(44f).padRight(10f)
            headerRow.add(Label(header, Label.LabelStyle(bodyFont, palette.espressoText))).expandX().left()
            card.add(headerRow).growX().row()
            card.add(Label(s.charPersonality(ch), Label.LabelStyle(smallFont, palette.softBrown)).apply { wrap = true })
                .growX().left().padTop(3f).row()

            val favNames = ch.favoriteRecipes.joinToString(", ") { s.recipeName(EconomyCatalog.recipe(it)) }
            val favLine = if (s.isTurkish) "Favorileri: $favNames" else "Favorites: $favNames"
            card.add(Label(favLine, Label.LabelStyle(smallFont, palette.leafDark)).apply { wrap = true })
                .growX().left().padTop(4f).row()

            val memText = mem?.oneLineMemory?.takeIf { it.isNotBlank() }
                ?: if (s.isTurkish) "Henüz anı yok — kafede servis yap!" else "No memory yet — serve them in the cafe!"
            card.add(Label("\"$memText\"", Label.LabelStyle(smallFont, palette.espressoText)).apply { wrap = true })
                .growX().left().padTop(4f)

            contentTable.add(card).growX().padBottom(8f).row()
        }
    }

    private fun maybeRequestMilestoneAiLine(
        order: CafeOrder,
        cardDef: com.tarlakafe.game.model.CharacterCard,
        recipeDef: com.tarlakafe.game.model.RecipeDef,
        nowMs: Long
    ) {
        val orderKey = "${order.tableIndex}_${order.characterId}_${order.arrivedAtMs}"
        if (orderKey in aiRequestedOrders) return
        val remote = game.platform.remoteConfig()
        val trigger = game.aiDialogue.detectMilestone(cardDef.id, nowMs) ?: return
        if (!game.aiDialogue.canUseAiToday(nowMs, remote.aiDialogueEnabled)) return

        aiRequestedOrders.add(orderKey)
        val prompt = game.aiDialogue.buildSafePrompt(cardDef, recipeDef, trigger, game.strings.isTurkish)
        game.platform.requestAiDialogueLine(prompt) { rawLine ->
            val validated = game.aiDialogue.validateOutput(rawLine)
            if (validated != null && game.aiDialogue.consumeAiQuota(System.currentTimeMillis(), remote.aiDialogueEnabled)) {
                Gdx.app.postRunnable {
                    order.dialogueLine = validated
                    game.persistState()
                    if (activeTab == Tab.CAFE) {
                        rebuildTabContent()
                    }
                }
            }
        }
    }

    private fun createButton(label: String, color: Color, btnFont: BitmapFont, onClick: () -> Unit): TextButton {
        val downColor = color.cpy().mul(0.88f)
        val style = TextButton.TextButtonStyle().apply {
            up = palette.roundedCard(color, radius = 10, withShadow = true)
            down = palette.roundedCard(downColor, radius = 10, withShadow = false)
            font = btnFont
            fontColor = palette.espressoText
        }
        return TextButton(label, style).apply {
            isTransform = true
            labelCell.pad(4f)
            addListener(object : ChangeListener() {
                override fun changed(event: ChangeEvent?, actor: Actor?) {
                    CozyEffectsOverlay.applySquashBounce(this@apply)
                    onClick()
                }
            })
        }
    }

    override fun render(delta: Float) {
        ScreenUtils.clear(palette.creamBg)

        // Refresh Farm countdown timers once per second while on Farm tab
        if (activeTab == Tab.FARM) {
            timerAccum += delta
            if (timerAccum >= 1.0f) {
                timerAccum = 0f
                val hasGrowing = game.state.farmPlots.any { !it.isEmpty() }
                if (hasGrowing) {
                    rebuildTabContent()
                }
            }
        }

        stage.act(delta)
        stage.draw()
    }

    override fun resize(width: Int, height: Int) {
        stage.viewport.update(width, height, true)
    }

    override fun dispose() {
        stage.dispose()
        fonts.dispose()
        icons.dispose()
        effects.dispose()
        palette.dispose()
    }
}
