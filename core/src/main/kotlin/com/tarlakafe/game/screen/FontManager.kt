package com.tarlakafe.game.screen

import com.badlogic.gdx.Gdx
import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.Texture
import com.badlogic.gdx.graphics.g2d.BitmapFont
import com.badlogic.gdx.graphics.g2d.freetype.FreeTypeFontGenerator

/**
 * Generates crisp rounded Nunito fonts with full Turkish character support via gdx-freetype.
 * Falls back cleanly to default BitmapFont if the font asset cannot be loaded.
 */
class FontManager {

    val smallFont: BitmapFont
    val bodyFont: BitmapFont
    val titleFont: BitmapFont

    init {
        val loaded: Triple<BitmapFont, BitmapFont, BitmapFont> = run {
            val fontFile = Gdx.files?.internal(FONT_PATH)
            if (fontFile != null && fontFile.exists()) {
                var generator: FreeTypeFontGenerator? = null
                try {
                    generator = FreeTypeFontGenerator(fontFile)
                    Triple(
                        generateFont(generator, size = 18, stroke = 0.55f),
                        generateFont(generator, size = 21, stroke = 0.75f),
                        generateFont(generator, size = 28, stroke = 1.1f)
                    )
                } catch (_: Throwable) {
                    Triple(fallbackFont(1.15f), fallbackFont(1.3f), fallbackFont(1.75f))
                } finally {
                    generator?.dispose()
                }
            } else {
                Triple(fallbackFont(1.15f), fallbackFont(1.3f), fallbackFont(1.75f))
            }
        }
        smallFont = loaded.first
        bodyFont = loaded.second
        titleFont = loaded.third
    }

    private fun generateFont(generator: FreeTypeFontGenerator, size: Int, stroke: Float = 0.5f): BitmapFont {
        val param = FreeTypeFontGenerator.FreeTypeFontParameter().apply {
            this.size = size
            color = Color.WHITE
            borderWidth = stroke
            borderColor = Color.WHITE
            characters = TURKISH_CHARSET
            minFilter = Texture.TextureFilter.Linear
            magFilter = Texture.TextureFilter.Linear
            genMipMaps = false
        }
        return generator.generateFont(param)
    }

    private fun fallbackFont(scale: Float): BitmapFont {
        return BitmapFont().apply { data.setScale(scale) }
    }

    fun dispose() {
        smallFont.dispose()
        bodyFont.dispose()
        titleFont.dispose()
    }

    companion object {
        const val FONT_PATH = "fonts/Nunito.ttf"
        const val TURKISH_CHARSET = FreeTypeFontGenerator.DEFAULT_CHARS +
            "ğĞşŞıİöÖüÜçÇâÂîÎûÛ★☆·—–…•₺"
    }
}
