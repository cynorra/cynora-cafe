package com.tarlakafe.game.screen

import com.badlogic.gdx.Gdx
import com.badlogic.gdx.ScreenAdapter
import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.Pixmap
import com.badlogic.gdx.graphics.Texture
import com.badlogic.gdx.graphics.g2d.BitmapFont
import com.badlogic.gdx.graphics.g2d.TextureRegion
import com.badlogic.gdx.scenes.scene2d.Actor
import com.badlogic.gdx.scenes.scene2d.Stage
import com.badlogic.gdx.scenes.scene2d.ui.Label
import com.badlogic.gdx.scenes.scene2d.ui.Table
import com.badlogic.gdx.scenes.scene2d.ui.TextButton
import com.badlogic.gdx.scenes.scene2d.utils.ChangeListener
import com.badlogic.gdx.scenes.scene2d.utils.TextureRegionDrawable
import com.badlogic.gdx.utils.Align
import com.badlogic.gdx.utils.ScreenUtils
import com.badlogic.gdx.utils.viewport.ExtendViewport
import com.tarlakafe.game.TarlaKafeGame
import com.tarlakafe.game.model.CropId

/**
 * Initial Scene2D shell using the 12-color pastel palette from Tab 1.pdf.
 * Provides Gate 1 verification actions (local harvest + save, AdMob test ad, Firebase ping).
 */
class HomeScreen(private val game: TarlaKafeGame) : ScreenAdapter() {

    private val stage = Stage(ExtendViewport(480f, 800f))
    private val font = BitmapFont().apply { data.setScale(1.45f) }
    private val titleFont = BitmapFont().apply { data.setScale(2.1f) }
    private val ownedTextures = mutableListOf<Texture>()

    private lateinit var hudLabel: Label
    private lateinit var statusLabel: Label

    // 12-color pastel palette
    private val creamBg = Color.valueOf("FAF3E8")
    private val warmSurface = Color.valueOf("F2E4CE")
    private val espressoText = Color.valueOf("3E2A20")
    private val meadowGreen = Color.valueOf("89C279")
    private val wheatGold = Color.valueOf("F0C565")
    private val skyPastel = Color.valueOf("8EC7E8")
    private val gemLavender = Color.valueOf("A68CE0")

    override fun show() {
        Gdx.input.inputProcessor = stage
        buildUi()
        refreshHud()
    }

    private fun buildUi() {
        stage.clear()
        val s = game.strings

        val titleStyle = Label.LabelStyle(titleFont, espressoText)
        val bodyStyle = Label.LabelStyle(font, espressoText)

        val root = Table().apply {
            setFillParent(true)
            pad(20f)
        }

        val headerCard = Table().apply {
            background = solidDrawable(warmSurface)
            pad(16f)
        }
        val titleLabel = Label(s.appTitle, titleStyle)
        val taglineLabel = Label(s.tagline, bodyStyle)
        hudLabel = Label("", bodyStyle).apply {
            setAlignment(Align.center)
            wrap = true
        }

        headerCard.add(titleLabel).row()
        headerCard.add(taglineLabel).padTop(4f).row()
        headerCard.add(hudLabel).growX().padTop(12f).row()

        val harvestBtn = createButton(s.harvestWheatButton, meadowGreen) {
            val current = game.state.cropsInventory[CropId.WHEAT.name] ?: 0
            game.state.cropsInventory[CropId.WHEAT.name] = current + 2
            game.state.xp += 5
            game.persistState()
            refreshHud()
            statusLabel.setText(
                if (s.isTurkish) "Buğday hasat edildi! Depo: ${current + 2}"
                else "Harvested Wheat! Storage: ${current + 2}"
            )
        }

        val adBtn = createButton(s.testAdButton, wheatGold) {
            statusLabel.setText(if (s.isTurkish) "Ödüllü reklam açılıyor..." else "Opening rewarded ad...")
            game.platform.showRewardedAd(
                placement = "gate1_test",
                onRewardEarned = {
                    Gdx.app.postRunnable {
                        game.state.gems += 1
                        game.persistState()
                        refreshHud()
                        statusLabel.setText(if (s.isTurkish) "Reklam ödülü: +1 Elmas!" else "Ad reward: +1 Gem!")
                    }
                },
                onUnavailable = { reason ->
                    Gdx.app.postRunnable {
                        statusLabel.setText("AdMob: $reason")
                    }
                }
            )
        }

        val firebaseBtn = createButton(s.testFirebaseButton, skyPastel) {
            statusLabel.setText(if (s.isTurkish) "Firebase kontrol ediliyor..." else "Checking Firebase...")
            game.platform.testFirebaseConnection { ok, message ->
                Gdx.app.postRunnable {
                    statusLabel.setText("Firebase (${if (ok) "OK" else "INFO"}): $message")
                }
            }
        }

        statusLabel = Label(s.statusReady, bodyStyle).apply {
            setAlignment(Align.center)
            wrap = true
        }

        val navBar = Table().apply {
            background = solidDrawable(warmSurface)
            pad(8f)
        }
        listOf(s.tabFarm, s.tabKitchen, s.tabCafe, s.tabInvest, s.tabNotebook).forEach { tabName ->
            val tabBtn = createButton(tabName, gemLavender) {
                statusLabel.setText("$tabName")
            }
            navBar.add(tabBtn).growX().height(48f).pad(3f)
        }

        root.add(headerCard).growX().row()
        root.add(harvestBtn).growX().height(60f).padTop(24f).row()
        root.add(adBtn).growX().height(60f).padTop(12f).row()
        root.add(firebaseBtn).growX().height(60f).padTop(12f).row()
        root.add(statusLabel).growX().padTop(20f).expandY().top().row()
        root.add(navBar).growX().padTop(12f)

        stage.addActor(root)
    }

    private fun refreshHud() {
        val st = game.state
        val s = game.strings
        val wheat = st.cropsInventory[CropId.WHEAT.name] ?: 0
        hudLabel.setText(
            "${s.coinsLabel(st.coins)}  |  ${s.gemsLabel(st.gems)}\n" +
                "${s.starLabel(st.starLevel)}  |  ${s.repLabel(st.reputation)}  |  Wheat: $wheat"
        )
    }

    private fun createButton(label: String, color: Color, onClick: () -> Unit): TextButton {
        val downColor = color.cpy().mul(0.88f)
        val style = TextButton.TextButtonStyle().apply {
            up = solidDrawable(color)
            down = solidDrawable(downColor)
            font = this@HomeScreen.font
            fontColor = espressoText
        }
        return TextButton(label, style).apply {
            addListener(object : ChangeListener() {
                override fun changed(event: ChangeEvent?, actor: Actor?) {
                    onClick()
                }
            })
        }
    }

    private fun solidDrawable(color: Color): TextureRegionDrawable {
        val pixmap = Pixmap(1, 1, Pixmap.Format.RGBA8888)
        pixmap.setColor(color)
        pixmap.fill()
        val texture = Texture(pixmap)
        pixmap.dispose()
        ownedTextures += texture
        return TextureRegionDrawable(TextureRegion(texture))
    }

    override fun render(delta: Float) {
        ScreenUtils.clear(creamBg)
        stage.act(delta)
        stage.draw()
    }

    override fun resize(width: Int, height: Int) {
        stage.viewport.update(width, height, true)
    }

    override fun dispose() {
        stage.dispose()
        font.dispose()
        titleFont.dispose()
        ownedTextures.forEach { it.dispose() }
        ownedTextures.clear()
    }
}
