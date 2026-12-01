package com.tarlakafe.game.screen

import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.Pixmap
import com.badlogic.gdx.graphics.Texture
import com.badlogic.gdx.graphics.g2d.TextureRegion
import com.badlogic.gdx.scenes.scene2d.utils.Drawable
import com.badlogic.gdx.scenes.scene2d.utils.TextureRegionDrawable
import com.tarlakafe.game.model.CharacterId
import com.tarlakafe.game.model.CropId

enum class CharacterExpression {
    HAPPY,
    THOUGHTFUL,
    SURPRISED,
    CONTENT
}

/**
 * Procedural flat-pastel icon & character portrait generator following Tab 1.pdf Art Direction:
 * - Strict 12-color palette, no outlines, soft bottom shadow, top-left highlight.
 * - All textures are cached and disposed cleanly together.
 */
class IconFactory(private val palette: UiPalette) {

    private val ownedTextures = mutableListOf<Texture>()
    private val cache = mutableMapOf<String, Drawable>()

    fun cropIcon(id: CropId): Drawable = cache.getOrPut("crop_${id.name}") {
        createIcon(48) { pm ->
            // Soft shadow
            pm.setColor(palette.softBrown.r, palette.softBrown.g, palette.softBrown.b, 0.18f)
            pm.fillCircle(24, 41, 14)

            when (id) {
                CropId.WHEAT -> {
                    pm.setColor(palette.wheatGold)
                    pm.fillCircle(24, 16, 9)
                    pm.fillCircle(17, 25, 8)
                    pm.fillCircle(31, 25, 8)
                    pm.setColor(palette.leafDark)
                    pm.fillRectangle(22, 26, 4, 15)
                }
                CropId.TOMATO -> {
                    pm.setColor(palette.tomatoCoral)
                    pm.fillCircle(24, 26, 15)
                    pm.setColor(palette.milkWhite.r, palette.milkWhite.g, palette.milkWhite.b, 0.35f)
                    pm.fillCircle(18, 20, 4)
                    pm.setColor(palette.leafDark)
                    pm.fillCircle(24, 12, 5)
                    pm.fillRectangle(17, 10, 14, 4)
                }
                CropId.STRAWBERRY -> {
                    pm.setColor(palette.strawberryPink)
                    pm.fillCircle(24, 23, 13)
                    pm.fillTriangle(12, 26, 36, 26, 24, 41)
                    pm.setColor(palette.milkWhite)
                    pm.fillCircle(20, 24, 2)
                    pm.fillCircle(28, 25, 2)
                    pm.fillCircle(24, 32, 2)
                    pm.setColor(palette.meadowGreen)
                    pm.fillRectangle(16, 9, 16, 5)
                }
                CropId.EGG -> {
                    pm.setColor(palette.milkWhite)
                    pm.fillCircle(24, 28, 13)
                    pm.fillCircle(24, 19, 10)
                    pm.setColor(palette.warmSurface)
                    pm.fillCircle(20, 21, 3)
                }
                CropId.MILK -> {
                    pm.setColor(palette.milkWhite)
                    pm.fillRectangle(15, 17, 18, 23)
                    pm.fillCircle(24, 17, 9)
                    pm.setColor(palette.skyPastel)
                    pm.fillRectangle(18, 8, 12, 6)
                    pm.fillRectangle(15, 25, 18, 6)
                }
                CropId.COFFEE -> {
                    pm.setColor(palette.softBrown)
                    pm.fillCircle(24, 25, 14)
                    pm.setColor(palette.espressoText)
                    pm.fillRectangle(23, 13, 2, 24)
                    pm.setColor(palette.warmSurface.r, palette.warmSurface.g, palette.warmSurface.b, 0.35f)
                    pm.fillCircle(18, 19, 3)
                }
            }
        }
    }

    fun characterAvatar(id: CharacterId, expression: CharacterExpression): Drawable =
        cache.getOrPut("char_${id.name}_${expression.name}") {
            createIcon(56) { pm ->
                val bg = when (id) {
                    CharacterId.SELIN -> palette.gemLavender
                    CharacterId.KEMAL_USTA -> palette.meadowGreen
                    CharacterId.DEFNE -> palette.strawberryPink
                    CharacterId.BORA -> palette.skyPastel
                    CharacterId.NINE_SUKRAN -> palette.wheatGold
                }
                // Badge circle
                pm.setColor(bg)
                pm.fillCircle(28, 28, 26)

                // Face
                pm.setColor(palette.creamBg)
                pm.fillCircle(28, 30, 16)

                // Hair / hat silhouette
                val hairColor = when (id) {
                    CharacterId.SELIN -> palette.espressoText
                    CharacterId.KEMAL_USTA -> palette.leafDark
                    CharacterId.DEFNE -> palette.softBrown
                    CharacterId.BORA -> palette.espressoText
                    CharacterId.NINE_SUKRAN -> palette.milkWhite
                }
                pm.setColor(hairColor)
                pm.fillCircle(28, 18, 15)
                if (id == CharacterId.KEMAL_USTA || id == CharacterId.BORA) {
                    // Gardener hat / courier cap brim
                    pm.fillRectangle(11, 16, 34, 5)
                }

                // Re-stamp lower face so hair frames top cleanly
                pm.setColor(palette.creamBg)
                pm.fillCircle(28, 31, 14)

                // Cheeks
                pm.setColor(palette.strawberryPink.r, palette.strawberryPink.g, palette.strawberryPink.b, 0.45f)
                pm.fillCircle(20, 33, 3)
                pm.fillCircle(36, 33, 3)

                // Eyes & mouth by expression
                pm.setColor(palette.espressoText)
                when (expression) {
                    CharacterExpression.HAPPY -> {
                        pm.fillCircle(22, 29, 2)
                        pm.fillCircle(34, 29, 2)
                        pm.fillCircle(28, 36, 4)
                        pm.setColor(palette.creamBg)
                        pm.fillRectangle(23, 32, 10, 4)
                    }
                    CharacterExpression.THOUGHTFUL -> {
                        pm.fillCircle(22, 29, 2)
                        pm.fillCircle(34, 29, 2)
                        pm.fillRectangle(25, 36, 6, 2)
                    }
                    CharacterExpression.SURPRISED -> {
                        pm.fillCircle(22, 28, 3)
                        pm.fillCircle(34, 28, 3)
                        pm.fillCircle(28, 37, 3)
                    }
                    CharacterExpression.CONTENT -> {
                        pm.fillRectangle(19, 29, 5, 2)
                        pm.fillRectangle(32, 29, 5, 2)
                        pm.fillRectangle(24, 36, 8, 2)
                    }
                }
            }
        }

    fun coffeeCupIcon(): Drawable = cache.getOrPut("ui_coffee_cup") {
        createIcon(44) { pm ->
            pm.setColor(palette.softBrown.r, palette.softBrown.g, palette.softBrown.b, 0.18f)
            pm.fillCircle(22, 37, 12)
            pm.setColor(palette.milkWhite)
            pm.fillRectangle(11, 16, 20, 18)
            pm.fillCircle(21, 34, 10)
            pm.fillCircle(32, 24, 5)
            pm.setColor(palette.warmSurface)
            pm.fillCircle(32, 24, 2)
            pm.setColor(palette.softBrown)
            pm.fillRectangle(13, 16, 16, 4)
        }
    }

    private fun createIcon(size: Int, draw: (Pixmap) -> Unit): Drawable {
        val pm = Pixmap(size, size, Pixmap.Format.RGBA8888)
        pm.setColor(0f, 0f, 0f, 0f)
        pm.fill()
        draw(pm)
        val tex = Texture(pm)
        tex.setFilter(Texture.TextureFilter.Linear, Texture.TextureFilter.Linear)
        pm.dispose()
        ownedTextures += tex
        return TextureRegionDrawable(TextureRegion(tex))
    }

    fun dispose() {
        ownedTextures.forEach { it.dispose() }
        ownedTextures.clear()
        cache.clear()
    }
}
