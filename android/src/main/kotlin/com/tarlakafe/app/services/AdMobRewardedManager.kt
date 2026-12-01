package com.tarlakafe.app.services

import android.app.Activity
import com.google.android.gms.ads.AdRequest
import com.google.android.gms.ads.FullScreenContentCallback
import com.google.android.gms.ads.LoadAdError
import com.google.android.gms.ads.MobileAds
import com.google.android.gms.ads.rewarded.RewardedAd
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback

/**
 * Manages Google Mobile Ads Rewarded Ads using Google's official test unit ID for Gate 1.
 */
class AdMobRewardedManager(private val activity: Activity) {

    private var rewardedAd: RewardedAd? = null
    private var isLoading = false

    fun initialize() {
        MobileAds.initialize(activity) {
            preload()
        }
    }

    fun preload() {
        activity.runOnUiThread {
            if (isLoading || rewardedAd != null) return@runOnUiThread
            isLoading = true
            val request = AdRequest.Builder().build()
            RewardedAd.load(
                activity,
                TEST_REWARDED_AD_UNIT_ID,
                request,
                object : RewardedAdLoadCallback() {
                    override fun onAdLoaded(ad: RewardedAd) {
                        rewardedAd = ad
                        isLoading = false
                    }

                    override fun onAdFailedToLoad(error: LoadAdError) {
                        rewardedAd = null
                        isLoading = false
                    }
                }
            )
        }
    }

    fun show(
        onRewardEarned: () -> Unit,
        onUnavailable: (reason: String) -> Unit
    ) {
        activity.runOnUiThread {
            val ad = rewardedAd
            if (ad == null) {
                preload()
                onUnavailable("Rewarded ad loading, try again in a moment")
                return@runOnUiThread
            }
            rewardedAd = null
            ad.fullScreenContentCallback = object : FullScreenContentCallback() {
                override fun onAdDismissedFullScreenContent() {
                    preload()
                }
            }
            ad.show(activity) {
                onRewardEarned()
            }
        }
    }

    companion object {
        // Google official Rewarded Ad test unit ID
        const val TEST_REWARDED_AD_UNIT_ID = "ca-app-pub-3940256099942544/5224354917"
    }
}
