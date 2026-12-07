using System;
using UnityEngine;

namespace TarlaKafe.Services
{
    /// <summary>
    /// Google Mobile Ads Rewarded Ad bridge for Unity.
    /// Define GOOGLE_MOBILE_ADS in Scripting Define Symbols after importing Google Mobile Ads Unity Plugin.
    /// In Editor without SDK, simulates a reward cleanly so gameplay can be tested immediately.
    /// </summary>
    public class AdMobBridge : MonoBehaviour
    {
        public const string TestRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";

        public void ShowRewardedAd(Action onRewardEarned, Action<string> onUnavailable)
        {
#if GOOGLE_MOBILE_ADS
            // Plug in RewardedAd.Load / ad.Show once Google Mobile Ads Unity package is imported.
            onUnavailable?.Invoke("AdMob SDK active — attach live ad loader");
#elif UNITY_EDITOR
            Debug.Log("[AdMobBridge] Simulated rewarded ad completed in Editor.");
            onRewardEarned?.Invoke();
#else
            // A player build without the ad SDK must never hand out free rewards.
            onUnavailable?.Invoke("Ad SDK not installed");
#endif
        }
    }
}
