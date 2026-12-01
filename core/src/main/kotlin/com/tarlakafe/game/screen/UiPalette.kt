package com.tarlakafe.game.screen

import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.Pixmap
import com.badlogic.gdx.graphics.Texture
import com.badlogic.gdx.graphics.g2d.NinePatch
import com.badlogic.gdx.graphics.g2d.TextureRegion
import com.badlogic.gdx.scenes.scene2d.utils.Drawable
import com.badlogic.gdx.scenes.scene2d.utils.NinePatchDrawable
import com.badlogic.gdx.scenes.scene2d.utils.TextureRegionDrawable

/**
 * 12-color pastel palette and procedural rounded-corner soft-shadow drawables
 * matching assets/data/style_palette.json (no outlines, soft shadow, rounded corners).
 */
class UiPalette {
    val creamBg: Color = Color.valueOf("FAF3E8")
    val warmSurface: Color = Color.valueOf("F2E4CE")
    val softBrown: Color = Color.valueOf("7A553E")
    val espressoText: Color = Color.valueOf("3E2A20")
    val meadowGreen: Color = Color.valueOf("89C279")
    val leafDark: Color = Color.valueOf("5B9455")
    val wheatGold: Color = Color.valueOf("F0C565")
    val tomatoCoral: Color = Color.valueOf("E86F5A")
    val strawberryPink: Color = Color.valueOf("F28BA8")
    val milkWhite: Color = Color.valueOf("FFFDF8")
    val skyPastel: Color = Color.valueOf("8EC7E8")
    val gemLavender: Color = Color.valueOf("A68CE0")

    private val ownedTextures = mutableListOf<Texture>()
    private val cardCache = mutableMapOf<String, Drawable>()

    fun roundedCard(fill: Color, radius: Int = 12, withShadow: Boolean = true): Drawable {
        val key = "${fill.toIntBits()}_${radius}_$withShadow"
        cardCache[key]?.let { return it }

        val shadowOffset = if (withShadow) 3 else 0
        val size = radius * 2 + 6 + shadowOffset
        val pixmap = Pixmap(size, size, Pixmap.Format.RGBA8888)
        pixmap.setColor(0f, 0f, 0f, 0f)
        pixmap.fill()

        if (withShadow) {
            val shadowColor = Color(softBrown.r, softBrown.g, softBrown.b, 0.16f)
            drawRoundedRect(pixmap, 0, shadowOffset, size - shadowOffset, size - shadowOffset, radius, shadowColor)
        }
        drawRoundedRect(pixmap, 0, 0, size - shadowOffset, size - shadowOffset, radius, fill)

        val texture = Texture(pixmap)
        texture.setFilter(Texture.TextureFilter.Linear, Texture.TextureFilter.Linear)
        pixmap.dispose()
        ownedTextures += texture

        val patch = NinePatch(
            TextureRegion(texture),
            radius + 1,
            radius + 1 + shadowOffset,
            radius + 1,
            radius + 1 + shadowOffset
        )
        return NinePatchDrawable(patch).also { cardCache[key] = it }
    }

    fun solid(fill: Color): Drawable {
        val pixmap = Pixmap(1, 1, Pixmap.Format.RGBA8888)
        pixmap.setColor(fill)
        pixmap.fill()
        val texture = Texture(pixmap)
        pixmap.dispose()
        ownedTextures += texture
        return TextureRegionDrawable(TextureRegion(texture))
    }

    private fun drawRoundedRect(
        pixmap: Pixmap,
        x: Int,
        y: Int,
        w: Int,
        h: Int,
        r: Int,
        color: Color
    ) {
        pixmap.setColor(color)
        pixmap.fillRectangle(x + r, y, w - 2 * r, h)
        pixmap.fillRectangle(x, y + r, w, h - 2 * r)
        pixmap.fillCircle(x + r, y + r, r)
        pixmap.fillCircle(x + w - r - 1, y + r, r)
        pixmap.fillCircle(x + r, y + h - r - 1, r)
        pixmap.fillCircle(x + w - r - 1, y + h - r - 1, r)
    }

    fun dispose() {
        ownedTextures.forEach { it.dispose() }
        ownedTextures.clear()
    }
}
