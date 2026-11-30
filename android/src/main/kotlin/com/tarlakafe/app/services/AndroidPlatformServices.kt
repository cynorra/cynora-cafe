package com.tarlakafe.app.services

import android.app.Activity
import android.content.Intent
import com.tarlakafe.game.platform.PlatformServices
import java.util.Locale

class AndroidPlatformServices(private val activity: Activity) : PlatformServices {

    private val adMob = AdMobRewardedManager(activity)
    private val firebase = FirebaseSyncManager(activity.applicationContext)

    fun initialize() {
        adMob.initialize()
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
}
