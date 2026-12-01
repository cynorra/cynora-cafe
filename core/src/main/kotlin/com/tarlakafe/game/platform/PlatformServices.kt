package com.tarlakafe.game.platform

data class RemoteConfigSnapshot(
    val aiDialogueEnabled: Boolean = true,
    val seasonalBonusMultiplier: Float = 1.20f
)

/**
 * Platform-specific services implemented by the Android module (AdMob, Firebase, Share).
 * Keeps :core completely decoupled from Android SDKs for fast unit testing.
 */
interface PlatformServices {
    fun isTurkishLocale(): Boolean

    fun showRewardedAd(
        placement: String,
        onRewardEarned: () -> Unit,
        onUnavailable: (reason: String) -> Unit
    )

    fun testFirebaseConnection(onResult: (ok: Boolean, message: String) -> Unit)

    fun syncSaveToCloud(saveJson: String, onResult: (ok: Boolean, message: String) -> Unit)

    fun logAnalyticsEvent(name: String, params: Map<String, String> = emptyMap())

    fun shareTextCard(title: String, body: String)

    fun shareImageCard(
        title: String,
        subtitle: String,
        body: String,
        badges: List<String> = emptyList()
    ) {
        shareTextCard(title, "$subtitle\n$body")
    }

    fun remoteConfig(): RemoteConfigSnapshot = RemoteConfigSnapshot()

    /**
     * Optional Firebase AI Logic (Gemini) milestone dialogue request.
     * Implementations must return null on error, offline, or when Remote Config disables AI.
     */
    fun requestAiDialogueLine(prompt: String, onResult: (String?) -> Unit) {
        onResult(null)
    }
}

object NoOpPlatformServices : PlatformServices {
    override fun isTurkishLocale(): Boolean = false

    override fun showRewardedAd(
        placement: String,
        onRewardEarned: () -> Unit,
        onUnavailable: (reason: String) -> Unit
    ) {
        onUnavailable("No-op platform")
    }

    override fun testFirebaseConnection(onResult: (ok: Boolean, message: String) -> Unit) {
        onResult(false, "No-op platform")
    }

    override fun syncSaveToCloud(saveJson: String, onResult: (ok: Boolean, message: String) -> Unit) {
        onResult(false, "No-op platform")
    }

    override fun logAnalyticsEvent(name: String, params: Map<String, String>) = Unit

    override fun shareTextCard(title: String, body: String) = Unit
}
