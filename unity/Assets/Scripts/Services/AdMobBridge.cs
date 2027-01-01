using System;
using UnityEngine;
#if GOOGLE_MOBILE_ADS && (UNITY_ANDROID || UNITY_IOS)
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
// Android has only a rewarded interstitial unit; iOS has a plain rewarded one.
#if UNITY_ANDROID
using Rewarded = GoogleMobileAds.Api.RewardedInterstitialAd;
#else
using Rewarded = GoogleMobileAds.Api.RewardedAd;
#endif
#endif

namespace TarlaKafe.Services
{
    /// <summary>
    /// Banner, interstitial and rewarded ads through Google Mobile Ads, with the consent form where the law asks for it.
    /// Real units only in store builds (TK_REAL_ADS); other builds use Google's test units, because tapping
    /// your own live ads can get the account closed. An empty unit id turns that format off.
    /// The editor simulates a watched ad.
    /// </summary>
    public class AdMobBridge : MonoBehaviour
    {
#if UNITY_IOS && TK_REAL_ADS
        private const string RewardedUnitId = "ca-app-pub-4674211063760769/7298680011";
        private const string BannerUnitId = "ca-app-pub-4674211063760769/7430541952";
        private const string InterstitialUnitId = ""; // no iOS interstitial unit yet
#elif UNITY_IOS
        private const string RewardedUnitId = "ca-app-pub-3940256099942544/1712485313";
        private const string BannerUnitId = "ca-app-pub-3940256099942544/2934735716";
        private const string InterstitialUnitId = "";
#elif TK_REAL_ADS
        private const string RewardedUnitId = "ca-app-pub-4674211063760769/9267824073";
        private const string BannerUnitId = "ca-app-pub-4674211063760769/8555921361";
        private const string InterstitialUnitId = "ca-app-pub-4674211063760769/2621068406";
#else
        private const string RewardedUnitId = "ca-app-pub-3940256099942544/5354046379";
        private const string BannerUnitId = "ca-app-pub-3940256099942544/6300978111";
        private const string InterstitialUnitId = "ca-app-pub-3940256099942544/1033173712";
#endif
        /// <summary>Quiet time at the start and after any full screen ad, before an interstitial.</summary>
        private const float InterstitialGap = 180f;

        /// <summary>True while an ad is on screen.</summary>
        public bool Busy { get; private set; }

        /// <summary>Screen pixels the banner covers at the bottom; the HUD stays above them.</summary>
        public float BannerPixels { get; private set; }

#if GOOGLE_MOBILE_ADS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private Rewarded _ad;
        private InterstitialAd _interstitial;
        private BannerView _banner;
        private bool _loadingInterstitial;
        private float _lastFullScreen;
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
            MobileAds.Initialize(status =>
            {
                Load();
                LoadInterstitial();
                ShowBanner();
            });
        }

        private void Load()
        {
            if (!_started || _loading || _ad != null) return;
            _loading = true;
            Rewarded.Load(RewardedUnitId, new AdRequest(), (ad, error) =>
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

        private void ShowBanner()
        {
            if (BannerUnitId.Length == 0) return;
            _banner = new BannerView(BannerUnitId, AdSize.Banner, AdPosition.Bottom);
            _banner.OnBannerAdLoaded += () =>
            {
                // The SDK counts native pixels; Unity may render at a lower resolution.
                BannerPixels = _banner.GetHeightInPixels() * Screen.height / Display.main.systemHeight;
            };
            _banner.OnBannerAdLoadFailed += error => Debug.LogWarning("Banner failed to load: " + error.GetMessage());
            _banner.LoadAd(new AdRequest());
        }

        private void LoadInterstitial()
        {
            if (!_started || InterstitialUnitId.Length == 0 || _loadingInterstitial || _interstitial != null) return;
            _loadingInterstitial = true;
            InterstitialAd.Load(InterstitialUnitId, new AdRequest(), (ad, error) =>
            {
                _loadingInterstitial = false;
                if (error != null)
                {
                    Debug.LogWarning("Interstitial failed to load: " + error.GetMessage());
                    return;
                }
                _interstitial = ad;
            });
        }

        /// <summary>Call at a natural break. Shows nothing if one is not ready or the last ad was recent.</summary>
        public void ShowInterstitialIfDue()
        {
            if (Busy || Time.realtimeSinceStartup - _lastFullScreen < InterstitialGap) return;
            if (_interstitial == null || !_interstitial.CanShowAd())
            {
                _interstitial?.Destroy();
                _interstitial = null;
                LoadInterstitial();
                return;
            }
            var ad = _interstitial;
            _interstitial = null;
            Busy = true;
            void Done()
            {
                Busy = false;
                _lastFullScreen = Time.realtimeSinceStartup;
                ad.Destroy();
                LoadInterstitial();
            }
            ad.OnAdFullScreenContentClosed += Done;
            ad.OnAdFullScreenContentFailed += error => Done();
            ad.Show();
        }

        private void OnDestroy() => _banner?.Destroy();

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
                _lastFullScreen = Time.realtimeSinceStartup;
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

        public void ShowInterstitialIfDue() => Debug.Log("[AdMobBridge] Simulated interstitial.");

        public void ShowRewardedAd(Action onRewardEarned, Action<string> onUnavailable)
        {
            Debug.Log("[AdMobBridge] Simulated rewarded ad.");
            onRewardEarned?.Invoke();
        }
#else
        public bool CanChangePrivacyOptions => false;

        public void ShowPrivacyOptions(Action<string> onError = null) { }

        public void ShowInterstitialIfDue() { }

        // A player build without the ad SDK must never hand out free rewards.
        public void ShowRewardedAd(Action onRewardEarned, Action<string> onUnavailable) =>
            onUnavailable?.Invoke("Ad SDK not installed");
#endif
    }
}
