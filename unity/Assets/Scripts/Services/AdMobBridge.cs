using System;
using UnityEngine;
#if GOOGLE_MOBILE_ADS && (UNITY_ANDROID || UNITY_IOS)
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace TarlaKafe.Services
{
    /// <summary>
    /// Rewarded ads through Google Mobile Ads, with the consent form where the law asks for it.
    /// Uses Google's test unit until a real one is set. The editor simulates a watched ad.
    /// </summary>
    public class AdMobBridge : MonoBehaviour
    {
#if UNITY_IOS
        public const string TestRewardedAdUnitId = "ca-app-pub-3940256099942544/1712485313";
#else
        public const string TestRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";
#endif

        /// <summary>True while an ad is on screen.</summary>
        public bool Busy { get; private set; }

#if GOOGLE_MOBILE_ADS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private RewardedAd _ad;
        private bool _started;
        private bool _loading;
        private int _failedLoads;

        public bool CanChangePrivacyOptions =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions(Action<string> onError = null)
        {
            ConsentForm.ShowPrivacyOptionsForm(formError =>
            {
                if (formError != null)
                {
                    Debug.LogWarning("Privacy options form failed: " + formError.Message);
                    onError?.Invoke(formError.Message);
                    return;
                }
                StartAds();
            });
        }

        private void Start()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning("Consent update failed: " + updateError.Message);
                    StartAds();
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("Consent form failed: " + formError.Message);
                    StartAds();
                });
            });
        }

        private void StartAds()
        {
            if (_started || !ConsentInformation.CanRequestAds()) return;
            _started = true;
            MobileAds.Initialize(status => Load());
        }

        private void Load()
        {
            if (!_started || _loading || _ad != null) return;
            _loading = true;
            RewardedAd.Load(TestRewardedAdUnitId, new AdRequest(), (ad, error) =>
            {
                _loading = false;
                if (error != null)
                {
                    Debug.LogWarning("Rewarded ad failed to load: " + error.GetMessage());
                    // Try again later (15 s doubling to 4 min) instead of waiting for the next tap.
                    Invoke(nameof(Load), 15f * (1 << Mathf.Min(_failedLoads++, 4)));
                    return;
                }
                _failedLoads = 0;
                _ad = ad;
            });
        }

        public void ShowRewardedAd(Action onRewardEarned, Action<string> onUnavailable)
        {
            if (_ad == null || !_ad.CanShowAd())
            {
                Load();
                onUnavailable?.Invoke("not loaded");
                return;
            }
            var ad = _ad;
            _ad = null;
            Busy = true;
            bool earned = false;
            // Reward after the ad closes, back on a visible game.
            ad.OnAdFullScreenContentClosed += () =>
            {
                Busy = false;
                ad.Destroy();
                Load();
                if (earned) onRewardEarned?.Invoke();
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                Busy = false;
                ad.Destroy();
                Load();
                onUnavailable?.Invoke(error.GetMessage());
            };
            ad.Show(reward => earned = true);
        }
#elif UNITY_EDITOR
        public bool CanChangePrivacyOptions => true;

        public void ShowPrivacyOptions(Action<string> onError = null)
        {
            Debug.Log("[AdMobBridge] Simulated privacy options form.");
        }

        public void ShowRewardedAd(Action onRewardEarned, Action<string> onUnavailable)
        {
            Debug.Log("[AdMobBridge] Simulated rewarded ad.");
            onRewardEarned?.Invoke();
        }
#else
        public bool CanChangePrivacyOptions => false;

        public void ShowPrivacyOptions(Action<string> onError = null) { }

        // A player build without the ad SDK must never hand out free rewards.
        public void ShowRewardedAd(Action onRewardEarned, Action<string> onUnavailable) =>
            onUnavailable?.Invoke("Ad SDK not installed");
#endif
    }
}
