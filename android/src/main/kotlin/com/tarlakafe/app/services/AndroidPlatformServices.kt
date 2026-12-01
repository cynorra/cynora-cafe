package com.tarlakafe.app.services

import android.app.Activity
import android.content.Intent
import androidx.core.content.FileProvider
import com.tarlakafe.game.platform.PlatformServices
import com.tarlakafe.game.platform.RemoteConfigSnapshot
import java.util.Locale

class AndroidPlatformServices(private val activity: Activity) : PlatformServices {

    private val adMob = AdMobRewardedManager(activity)
    private val firebase = FirebaseSyncManager(activity.applicationContext)

    fun initialize() {
        adMob.initialize()
        firebase.initializeRemoteConfig()
    }

    override fun isTurkishLocale(): Boolean {
        return Locale.getDefault().language.equals("tr", ignoreCase = true)
    }

    override fun showRewardedAd(
        placement: String,
        onRewardEarned: () -> Unit,
        onUnavailable: (reason: String) -> Unit
    ) {
        adMob.show(
            onRewardEarned = {
                firebase.logEvent("rewarded_ad_completed", mapOf("placement" to placement))
                onRewardEarned()
            },
            onUnavailable = onUnavailable
        )
    }

    override fun testFirebaseConnection(onResult: (ok: Boolean, message: String) -> Unit) {
        firebase.testConnection(onResult)
    }

    override fun syncSaveToCloud(saveJson: String, onResult: (ok: Boolean, message: String) -> Unit) {
        firebase.uploadSave(saveJson, onResult)
    }

    override fun logAnalyticsEvent(name: String, params: Map<String, String>) {
        firebase.logEvent(name, params)
    }

    override fun shareTextCard(title: String, body: String) {
        activity.runOnUiThread {
            val intent = Intent(Intent.ACTION_SEND).apply {
                type = "text/plain"
                putExtra(Intent.EXTRA_SUBJECT, title)
                putExtra(Intent.EXTRA_TEXT, body)
            }
            activity.startActivity(Intent.createChooser(intent, title))
        }
    }

    override fun shareImageCard(
        title: String,
        subtitle: String,
        body: String,
        badges: List<String>
    ) {
        activity.runOnUiThread {
            try {
                val pngFile = ShareCardGenerator.renderCardPng(
                    context = activity.applicationContext,
                    title = title,
                    subtitle = subtitle,
                    body = body,
                    badges = badges
                )
                val uri = FileProvider.getUriForFile(
                    activity,
                    "${activity.packageName}.fileprovider",
                    pngFile
                )
                val intent = Intent(Intent.ACTION_SEND).apply {
                    type = "image/png"
                    putExtra(Intent.EXTRA_STREAM, uri)
                    putExtra(Intent.EXTRA_TEXT, "$title — $body")
                    addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
                }
                activity.startActivity(Intent.createChooser(intent, title))
            } catch (_: Throwable) {
                shareTextCard(title, "$subtitle\n$body")
            }
        }
    }

    override fun remoteConfig(): RemoteConfigSnapshot = firebase.currentRemoteConfig()

    override fun requestAiDialogueLine(prompt: String, onResult: (String?) -> Unit) {
        if (!firebase.isConfigured() || !firebase.currentRemoteConfig().aiDialogueEnabled) {
            onResult(null)
            return
        }
        // Firebase AI Logic (Gemini) hook point: falls back seamlessly to local template until
        // Firebase AI Logic is enabled in the Firebase Console for this project.
        onResult(null)
    }
}
