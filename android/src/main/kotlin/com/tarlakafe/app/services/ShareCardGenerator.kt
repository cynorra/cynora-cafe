package com.tarlakafe.app.services

import android.content.Context
import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.RectF
import android.graphics.Typeface
import java.io.File
import java.io.FileOutputStream

/**
 * Generates a 960x640 pastel shareable PNG card (Cafe layout / Character quote / Milestone)
 * using the 12-color palette from assets/data/style_palette.json.
 */
object ShareCardGenerator {

    fun renderCardPng(
        context: Context,
        title: String,
        subtitle: String,
        body: String,
        badges: List<String>
    ): File {
        val width = 960
        val height = 640
        val bitmap = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888)
        val canvas = Canvas(bitmap)

        // Cream background
        canvas.drawColor(Color.parseColor("#FAF3E8"))

        val paint = Paint(Paint.ANTI_ALIAS_FLAG)

        // Outer soft shadow + warm card surface
        paint.color = Color.argb(38, 122, 85, 62)
        canvas.drawRoundRect(RectF(44f, 52f, width - 36f, height - 36f), 40f, 40f, paint)
        paint.color = Color.parseColor("#FFFDF8")
        canvas.drawRoundRect(RectF(40f, 40f, width - 40f, height - 48f), 40f, 40f, paint)

        // Header warm pastel banner
        paint.color = Color.parseColor("#F2E4CE")
        canvas.drawRoundRect(RectF(72f, 72f, width - 72f, 198f), 28f, 28f, paint)

        // Decorative pastel dots (top-right)
        paint.color = Color.parseColor("#89C279")
        canvas.drawCircle(width - 140f, 135f, 18f, paint)
        paint.color = Color.parseColor("#F0C565")
        canvas.drawCircle(width - 188f, 135f, 18f, paint)
        paint.color = Color.parseColor("#F28BA8")
        canvas.drawCircle(width - 236f, 135f, 18f, paint)

        // Title & subtitle
        val titlePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = Color.parseColor("#3E2A20")
            textSize = 46f
            typeface = Typeface.create(Typeface.SANS_SERIF, Typeface.BOLD)
        }
        canvas.drawText(title, 104f, 134f, titlePaint)

        val subPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = Color.parseColor("#7A553E")
            textSize = 26f
        }
        canvas.drawText(subtitle, 104f, 174f, subPaint)

        // Body text (wrapped manually into lines)
        val bodyPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = Color.parseColor("#3E2A20")
            textSize = 34f
        }
        val lines = wrapText(body, bodyPaint, width - 208f)
        var y = 266f
        lines.take(4).forEach { line ->
            canvas.drawText(line, 104f, y, bodyPaint)
            y += 46f
        }

        // Decor / stat pastel pills
        var pillX = 104f
        val pillY = height - 168f
        val pillPaint = Paint(Paint.ANTI_ALIAS_FLAG)
        val pillTextPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = Color.parseColor("#3E2A20")
            textSize = 24f
            typeface = Typeface.create(Typeface.SANS_SERIF, Typeface.BOLD)
        }
        val pillColors = listOf("#89C279", "#F0C565", "#8EC7E8", "#F28BA8")
        badges.take(4).forEachIndexed { idx, badge ->
            val tw = pillTextPaint.measureText(badge)
            val pw = tw + 40f
            if (pillX + pw < width - 80f) {
                pillPaint.color = Color.parseColor(pillColors[idx % pillColors.size])
                canvas.drawRoundRect(RectF(pillX, pillY, pillX + pw, pillY + 48f), 24f, 24f, pillPaint)
                canvas.drawText(badge, pillX + 20f, pillY + 32f, pillTextPaint)
                pillX += pw + 14f
            }
        }

        // Footer watermark
        val footerPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = Color.parseColor("#7A553E")
            textSize = 22f
        }
        canvas.drawText("Tarla & Kafe · Farm & Cafe", 104f, height - 76f, footerPaint)

        val dir = File(context.cacheDir, "shared").apply { mkdirs() }
        val outFile = File(dir, "tarla_kafe_card.png")
        FileOutputStream(outFile).use { fos ->
            bitmap.compress(Bitmap.CompressFormat.PNG, 95, fos)
        }
        bitmap.recycle()
        return outFile
    }

    private fun wrapText(text: String, paint: Paint, maxWidth: Float): List<String> {
        val words = text.split(Regex("\\s+"))
        val lines = mutableListOf<String>()
        var current = StringBuilder()
        for (word in words) {
            val candidate = if (current.isEmpty()) word else "$current $word"
            if (paint.measureText(candidate) <= maxWidth) {
                current = StringBuilder(candidate)
            } else {
                if (current.isNotEmpty()) lines += current.toString()
                current = StringBuilder(word)
            }
        }
        if (current.isNotEmpty()) lines += current.toString()
        return lines
    }
}
