using System;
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

#if ADMOB_SDK_INSTALLED
        private BannerView _bannerView;
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;
        private bool _isInitialized;
#endif

        public bool IsRewardedReady
        {
            get
            {
#if ADMOB_SDK_INSTALLED
                return _rewardedAd != null && _rewardedAd.CanShowAd();
#else
                // Simulator fallback before Google Mobile Ads SDK package is imported
                return true;
#endif
            }
        }

        public void Initialize()
        {
#if ADMOB_SDK_INSTALLED
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(initStatus =>
            {
                _isInitialized = true;
                Debug.Log("[AdMob] Initialized (" + (AdMobConfig.UseTestAds ? "TEST MODE" : "PRODUCTION") + ").");
                LoadBanner();
                LoadInterstitial();
                LoadRewarded();
            });
#else
            Debug.Log("[AdMob] Running in mock mode. Import Google Mobile Ads Unity SDK and run 'BlockBlast -> AdMob -> 2. Sync AdMob Define & Manifest App ID' to activate live ads.");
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

                // Chi trao thuong & hien popup SAU KHI nguoi choi dong man hinh quang cao quay lai game,
                // va CHI khi AdMob xac nhan da xem du thoi luong (earned == true).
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
                    onFailedOrClosedEarly?.Invoke("AD FAILED - TRY AGAIN");
                    activeAd.Destroy();
                    LoadRewarded();
                };

                activeAd.Show(reward =>
                {
                    // Callback nay CHI duoc Google AdMob goi khi nguoi dung da xem du so giay quy dinh
                    earned = true;
                });
            }
            else
            {
                Debug.Log("[AdMob] Rewarded ad not ready yet, reloading.");
                LoadRewarded();
                onFailedOrClosedEarly?.Invoke("AD LOADING - TRY AGAIN IN 3S");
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
            _bannerView.OnBannerAdLoadFailed += error =>
            {
                Debug.LogWarning("[AdMob] Banner load failed: " + error.GetMessage());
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
                    Debug.LogWarning("[AdMob] Interstitial load failed: " + (error != null ? error.GetMessage() : "null"));
                    return;
                }

                _interstitialAd = ad;
                _interstitialAd.OnAdFullScreenContentClosed += LoadInterstitial;
                _interstitialAd.OnAdFullScreenContentFailed += err =>
                {
                    Debug.LogWarning("[AdMob] Interstitial show failed: " + err.GetMessage());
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
                    Debug.LogWarning("[AdMob] Rewarded load failed: " + (error != null ? error.GetMessage() : "null"));
                    return;
                }

                _rewardedAd = ad;
                _rewardedAd.OnAdFullScreenContentFailed += err =>
                {
                    Debug.LogWarning("[AdMob] Rewarded show failed: " + err.GetMessage());
                    LoadRewarded();
                };
            });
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
