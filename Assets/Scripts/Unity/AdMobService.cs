using System;
using System.Collections;
using UnityEngine;
#if ADMOB_SDK_INSTALLED
using GoogleMobileAds.Api;
#endif

namespace BlockBlast.Unity
{
    public sealed class AdMobService : MonoBehaviour
    {
        private int _roundsSinceInterstitial;
        private float _lastInterstitialTime = -999f;

        public string DiagnosticSummary { get; private set; } = "AdMob: Initializing...";
        public string LastRewardError { get; private set; } = string.Empty;

#if ADMOB_SDK_INSTALLED
        private BannerView _bannerView;
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;
        private bool _isInitialized;
        private int _bannerRetryAttempt;
        private int _interstitialRetryAttempt;
        private int _rewardedRetryAttempt;
#endif

        public bool IsRewardedReady
        {
            get
            {
#if ADMOB_SDK_INSTALLED
                return _rewardedAd != null && _rewardedAd.CanShowAd();
#else
                return true;
#endif
            }
        }

        public void Initialize()
        {
            AdMobConfig.Reload();

#if ADMOB_SDK_INSTALLED
            string modeLabel = AdMobConfig.UseTestAds ? "TEST" : "LIVE";
            DiagnosticSummary = "AdMob LIVE SDK (" + modeLabel + ") - Init...";

            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(initStatus =>
            {
                _isInitialized = true;
                DiagnosticSummary = "AdMob OK (" + modeLabel + ") | Loading...";
                Debug.Log("[AdMob] Initialized (" + modeLabel + ").");
                LoadBanner();
                LoadInterstitial();
                LoadRewarded();
            });
#else
            DiagnosticSummary = "AdMob MOCK (SDK chưa bật ADMOB_SDK_INSTALLED)";
            Debug.Log("[AdMob] Running in mock mode. Import Google Mobile Ads Unity SDK and run 'BlockBlast -> AdMob -> 3. Sync AdMob Define & Manifest App ID'.");
#endif
        }

        public void NotifyRoundEndedAndMaybeShowInterstitial()
        {
            _roundsSinceInterstitial++;
            if (_roundsSinceInterstitial < AdMobConfig.InterstitialEveryNRounds)
            {
                return;
            }

            if (Time.unscaledTime - _lastInterstitialTime < AdMobConfig.InterstitialCooldownSeconds)
            {
                return;
            }

            if (TryShowInterstitial())
            {
                _roundsSinceInterstitial = 0;
                _lastInterstitialTime = Time.unscaledTime;
            }
        }

        public bool TryShowInterstitial()
        {
#if ADMOB_SDK_INSTALLED
            if (_interstitialAd != null && _interstitialAd.CanShowAd())
            {
                _interstitialAd.Show();
                return true;
            }

            LoadInterstitial();
            return false;
#else
            Debug.Log("[AdMob Mock] Interstitial shown.");
            return true;
#endif
        }

        public void ShowRewardedRevive(Action onRewardEarned, Action<string> onFailedOrClosedEarly)
        {
            ShowRewardedAd(onRewardEarned, onFailedOrClosedEarly);
        }

        public void ShowRewardedAd(Action onRewardEarned, Action<string> onFailedOrClosedEarly)
        {
#if ADMOB_SDK_INSTALLED
            if (_rewardedAd != null && _rewardedAd.CanShowAd())
            {
                bool earned = false;
                RewardedAd activeAd = _rewardedAd;
                _rewardedAd = null;

                activeAd.OnAdFullScreenContentClosed += () =>
                {
                    if (earned)
                    {
                        onRewardEarned?.Invoke();
                    }
                    else
                    {
                        onFailedOrClosedEarly?.Invoke("WATCH FULL AD TO CLAIM REWARD!");
                    }

                    activeAd.Destroy();
                    LoadRewarded();
                };

                activeAd.OnAdFullScreenContentFailed += error =>
                {
                    string err = FormatError(error);
                    LastRewardError = err;
                    DiagnosticSummary = "Reward Show Err: " + err;
                    onFailedOrClosedEarly?.Invoke("AD FAILED (" + err + ")");
                    activeAd.Destroy();
                    LoadRewarded();
                };

                activeAd.Show(reward =>
                {
                    // Chi duoc Google AdMob goi khi nguoi dung da xem du giay
                    earned = true;
                });
            }
            else
            {
                Debug.Log("[AdMob] Rewarded ad not ready yet, reloading.");
                LoadRewarded();
                string detail = string.IsNullOrEmpty(LastRewardError)
                    ? "AD LOADING - TRY AGAIN IN 3S"
                    : "AD NOT READY (" + LastRewardError + ")";
                onFailedOrClosedEarly?.Invoke(detail);
            }
#else
            Debug.Log("[AdMob Mock] Rewarded ad watched -> granting reward!");
            onRewardEarned?.Invoke();
#endif
        }

#if ADMOB_SDK_INSTALLED
        private void LoadBanner()
        {
            if (!_isInitialized) return;
            DestroyBanner();

            AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _bannerView = new BannerView(AdMobConfig.ActiveBannerId, adaptiveSize, AdPosition.Bottom);
            _bannerView.OnBannerAdLoaded += () =>
            {
                _bannerRetryAttempt = 0;
                UpdateReadySummary();
            };
            _bannerView.OnBannerAdLoadFailed += error =>
            {
                string err = FormatError(error);
                Debug.LogWarning("[AdMob] Banner load failed: " + err);
                DiagnosticSummary = "Banner Err: " + err;
                ScheduleRetry(ref _bannerRetryAttempt, LoadBanner);
            };
            _bannerView.LoadAd(new AdRequest());
        }

        private void LoadInterstitial()
        {
            if (!_isInitialized) return;
            DestroyInterstitial();

            InterstitialAd.Load(AdMobConfig.ActiveInterstitialId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    string err = FormatError(error);
                    Debug.LogWarning("[AdMob] Interstitial load failed: " + err);
                    ScheduleRetry(ref _interstitialRetryAttempt, LoadInterstitial);
                    return;
                }

                _interstitialRetryAttempt = 0;
                _interstitialAd = ad;
                UpdateReadySummary();
                _interstitialAd.OnAdFullScreenContentClosed += LoadInterstitial;
                _interstitialAd.OnAdFullScreenContentFailed += err =>
                {
                    Debug.LogWarning("[AdMob] Interstitial show failed: " + FormatError(err));
                    LoadInterstitial();
                };
            });
        }

        private void LoadRewarded()
        {
            if (!_isInitialized) return;
            DestroyRewarded();

            RewardedAd.Load(AdMobConfig.ActiveRewardedId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    string err = FormatError(error);
                    LastRewardError = err;
                    DiagnosticSummary = "Reward Err: " + err;
                    Debug.LogWarning("[AdMob] Rewarded load failed: " + err);
                    ScheduleRetry(ref _rewardedRetryAttempt, LoadRewarded);
                    return;
                }

                _rewardedRetryAttempt = 0;
                LastRewardError = string.Empty;
                _rewardedAd = ad;
                UpdateReadySummary();
            });
        }

        private void UpdateReadySummary()
        {
            string modeLabel = AdMobConfig.UseTestAds ? "TEST" : "LIVE";
            string rState = (_rewardedAd != null && _rewardedAd.CanShowAd()) ? "R:OK" : "R:..";
            string iState = (_interstitialAd != null && _interstitialAd.CanShowAd()) ? "I:OK" : "I:..";
            DiagnosticSummary = "AdMob " + modeLabel + " | " + rState + " " + iState;
        }

        private void ScheduleRetry(ref int attempt, Action retryAction)
        {
            if (attempt >= 5) return;
            attempt++;
            float delay = Mathf.Min(30f, 3f * Mathf.Pow(2f, attempt - 1));
            StartCoroutine(RetryCoroutine(delay, retryAction));
        }

        private IEnumerator RetryCoroutine(float delay, Action retryAction)
        {
            yield return new WaitForSecondsRealtime(delay);
            retryAction?.Invoke();
        }

        private static string FormatError(AdError error)
        {
            if (error == null) return "Unknown";
            return "Code " + error.GetCode() + ": " + error.GetMessage();
        }

        private void DestroyBanner()
        {
            if (_bannerView != null)
            {
                _bannerView.Destroy();
                _bannerView = null;
            }
        }

        private void DestroyInterstitial()
        {
            if (_interstitialAd != null)
            {
                _interstitialAd.Destroy();
                _interstitialAd = null;
            }
        }

        private void DestroyRewarded()
        {
            if (_rewardedAd != null)
            {
                _rewardedAd.Destroy();
                _rewardedAd = null;
            }
        }
#endif

        private void OnDestroy()
        {
#if ADMOB_SDK_INSTALLED
            DestroyBanner();
            DestroyInterstitial();
            DestroyRewarded();
#endif
        }
    }
}
