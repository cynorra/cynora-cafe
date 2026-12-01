package com.tarlakafe.game.screen

import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.Pixmap
import com.badlogic.gdx.graphics.Texture
import com.badlogic.gdx.graphics.g2d.Batch
import com.badlogic.gdx.graphics.g2d.BitmapFont
import com.badlogic.gdx.math.Interpolation
import com.badlogic.gdx.math.MathUtils
import com.badlogic.gdx.scenes.scene2d.Actor
import com.badlogic.gdx.scenes.scene2d.Touchable
import com.badlogic.gdx.scenes.scene2d.actions.Actions
import com.badlogic.gdx.utils.Align

/**
 * Cozy micro-animations overlay:
 * - Squash-and-stretch button/card feedback
 * - Harvest/serve pastel star burst particles
 * - Floating +Coins/+XP toast popups
 * - Gentle cafe coffee steam wisps
 */
class CozyEffectsOverlay(
    private val palette: UiPalette,
    private val toastFont: BitmapFont
) : Actor() {

    private data class SparkleParticle(
        var x: Float,
        var y: Float,
        var vx: Float,
        var vy: Float,
        var size: Float,
        var age: Float = 0f,
        var maxAge: Float = 0.75f,
        val color: Color
    )

    private data class SteamWisp(
        var x: Float,
        var y: Float,
        var vx: Float,
        var vy: Float,
        var radius: Float,
        var age: Float = 0f,
        var maxAge: Float = 2.4f
    )

    private data class FloatingToast(
        val text: String,
        var x: Float,
        var y: Float,
        var age: Float = 0f,
        var maxAge: Float = 1.25f,
        val color: Color
    )

    private val dotTexture: Texture
    private val sparkles = mutableListOf<SparkleParticle>()
    private val steamWisps = mutableListOf<SteamWisp>()
    private val toasts = mutableListOf<FloatingToast>()

    var steamEnabled: Boolean = false
    var steamOriginX: Float = 240f
    var steamOriginY: Float = 660f
    private var steamSpawnTimer: Float = 0f

    init {
        touchable = Touchable.disabled
        val pm = Pixmap(16, 16, Pixmap.Format.RGBA8888)
        pm.setColor(Color.WHITE)
        pm.fillCircle(8, 8, 7)
        dotTexture = Texture(pm)
        dotTexture.setFilter(Texture.TextureFilter.Linear, Texture.TextureFilter.Linear)
        pm.dispose()
    }

    fun spawnStarBurst(stageX: Float, stageY: Float, accent: Color = palette.wheatGold, count: Int = 10) {
        val colors = listOf(accent, palette.wheatGold, palette.meadowGreen, palette.strawberryPink)
        repeat(count) { i ->
            val angle = (i.toFloat() / count) * MathUtils.PI2 + MathUtils.random(-0.25f, 0.25f)
            val speed = MathUtils.random(55f, 130f)
            sparkles += SparkleParticle(
                x = stageX,
                y = stageY,
                vx = MathUtils.cos(angle) * speed,
                vy = MathUtils.sin(angle) * speed + 35f,
                size = MathUtils.random(7f, 13f),
                maxAge = MathUtils.random(0.55f, 0.9f),
                color = colors[i % colors.size]
            )
        }
    }

    fun spawnFloatingToast(text: String, stageX: Float, stageY: Float, color: Color = palette.leafDark) {
        toasts += FloatingToast(
            text = text,
            x = stageX,
            y = stageY,
            color = color
        )
    }

    override fun act(delta: Float) {
        super.act(delta)

        // Update sparkles
        val sparkleIt = sparkles.iterator()
        while (sparkleIt.hasNext()) {
            val p = sparkleIt.next()
            p.age += delta
            if (p.age >= p.maxAge) {
                sparkleIt.remove()
            } else {
                p.x += p.vx * delta
                p.y += p.vy * delta
                p.vy -= 140f * delta // gentle gravity
            }
        }

        // Update floating toasts
        val toastIt = toasts.iterator()
        while (toastIt.hasNext()) {
            val t = toastIt.next()
            t.age += delta
            if (t.age >= t.maxAge) {
                toastIt.remove()
            } else {
                t.y += 42f * delta
            }
        }

        // Gentle cafe coffee steam wisps
        if (steamEnabled) {
            steamSpawnTimer += delta
            if (steamSpawnTimer >= 0.45f) {
                steamSpawnTimer = 0f
                steamWisps += SteamWisp(
                    x = steamOriginX + MathUtils.random(-14f, 14f),
                    y = steamOriginY,
                    vx = MathUtils.random(-8f, 8f),
                    vy = MathUtils.random(18f, 30f),
                    radius = MathUtils.random(6f, 11f),
                    maxAge = MathUtils.random(1.8f, 2.6f)
                )
            }
        }
        val steamIt = steamWisps.iterator()
        while (steamIt.hasNext()) {
            val w = steamIt.next()
            w.age += delta
            if (w.age >= w.maxAge) {
                steamIt.remove()
            } else {
                w.x += (w.vx + MathUtils.sin(w.age * 3.2f) * 8f) * delta
                w.y += w.vy * delta
                w.radius += 3.5f * delta
            }
        }
    }

    override fun draw(batch: Batch, parentAlpha: Float) {
        val prevColor = batch.color.cpy()

        // Draw soft steam wisps
        steamWisps.forEach { w ->
            val t = (w.age / w.maxAge).coerceIn(0f, 1f)
            val alpha = MathUtils.sin(t * MathUtils.PI) * 0.35f * parentAlpha
            batch.setColor(palette.milkWhite.r, palette.milkWhite.g, palette.milkWhite.b, alpha)
            val d = w.radius * 2f
            batch.draw(dotTexture, w.x - w.radius, w.y - w.radius, d, d)
        }

        // Draw star sparkles
        sparkles.forEach { p ->
            val t = (p.age / p.maxAge).coerceIn(0f, 1f)
            val alpha = (1f - t) * parentAlpha
            val curSize = p.size * (1f - 0.35f * t)
            batch.setColor(p.color.r, p.color.g, p.color.b, alpha)
            batch.draw(dotTexture, p.x - curSize * 0.5f, p.y - curSize * 0.5f, curSize, curSize)
        }

        // Draw floating toasts
        toasts.forEach { toast ->
            val t = (toast.age / toast.maxAge).coerceIn(0f, 1f)
            val alpha = (1f - t * t) * parentAlpha
            toastFont.setColor(toast.color.r, toast.color.g, toast.color.b, alpha)
            toastFont.draw(batch, toast.text, toast.x - 140f, toast.y, 280f, Align.center, false)
        }
        toastFont.setColor(Color.WHITE)
        batch.color = prevColor
    }

    fun dispose() {
        dotTexture.dispose()
    }

    companion object {
        fun applySquashBounce(actor: Actor) {
            actor.setOrigin(Align.center)
            actor.clearActions()
            actor.addAction(
                Actions.sequence(
                    Actions.scaleTo(0.93f, 1.07f, 0.055f, Interpolation.sineOut),
                    Actions.scaleTo(1.04f, 0.96f, 0.06f, Interpolation.sineIn),
                    Actions.scaleTo(1f, 1f, 0.055f, Interpolation.sineOut)
                )
            )
        }
    }
}
