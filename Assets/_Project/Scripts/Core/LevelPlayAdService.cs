using System;
using System.Collections;
using UnityEngine;
#if LEVELPLAY_SDK
using Unity.Services.LevelPlay;
#endif

namespace StackReplica
{
    /// <summary>
    /// Unity LevelPlay (Ads Mediation) implementation of IAdService for Rewarded and Interstitial ads.
    /// Initializes LevelPlay early, creates ad objects after init succeeds, pauses/mutes during
    /// playback, and falls back safely if init or loading fails.
    /// </summary>
    public class LevelPlayAdService : MonoBehaviour, IAdService
    {
        [SerializeField] AdsConfig config;

        readonly NullAdService fallback = new NullAdService();

#if LEVELPLAY_SDK
        LevelPlayRewardedAd rewardedAd;
        LevelPlayInterstitialAd interstitialAd;
        Action<bool> pendingRewardedCallback;
        Action pendingInterstitialCallback;
        Coroutine closeWaitRoutine;
        Coroutine rewardedRetryRoutine;
        Coroutine interstitialRetryRoutine;
        bool initialized;
        bool rewardEarned;
        bool closedPending;
#endif

        public bool IsRewardedReady
        {
            get
            {
#if LEVELPLAY_SDK
                return initialized && rewardedAd != null && rewardedAd.IsAdReady();
#else
                return fallback.IsRewardedReady;
#endif
            }
        }

        public bool IsInterstitialReady
        {
            get
            {
#if LEVELPLAY_SDK
                return initialized && interstitialAd != null && interstitialAd.IsAdReady();
#else
                return fallback.IsInterstitialReady;
#endif
            }
        }

        void Awake()
        {
#if LEVELPLAY_SDK
            if (config == null || string.IsNullOrEmpty(config.androidAppKey))
            {
                Debug.LogWarning("LevelPlayAdService: AdsConfig or Android App Key is missing; ads disabled.", this);
                return;
            }

            LevelPlay.OnInitSuccess += HandleInitSuccess;
            LevelPlay.OnInitFailed += HandleInitFailed;

            if (config.enableTestSuite)
            {
                // Must be set before LevelPlay.Init so test mode / Test Suite hooks correctly.
                LevelPlay.SetMetaData("is_test_suite", "enable");
            }

            LevelPlay.Init(config.androidAppKey);
#endif
        }

        public void ShowRewarded(Action<bool> onDone)
        {
#if LEVELPLAY_SDK
            if (!IsRewardedReady || pendingRewardedCallback != null)
            {
                SetAdMuted(false);
                onDone?.Invoke(false);
                return;
            }

            pendingRewardedCallback = onDone;
            rewardEarned = false;
            closedPending = false;
            SetAdMuted(true);
            Debug.Log("[Ads] Showing rewarded");
            rewardedAd.ShowAd();
#else
            fallback.ShowRewarded(onDone);
#endif
        }

        public void ShowInterstitial(Action onClosed)
        {
#if LEVELPLAY_SDK
            if (!IsInterstitialReady || pendingInterstitialCallback != null)
            {
                SetAdMuted(false);
                onClosed?.Invoke();
                return;
            }

            pendingInterstitialCallback = onClosed;
            SetAdMuted(true);
            interstitialAd.ShowAd();
#else
            fallback.ShowInterstitial(onClosed);
#endif
        }

#if LEVELPLAY_SDK
        void HandleInitSuccess(LevelPlayConfiguration cfg)
        {
            Debug.Log("LevelPlay SDK initialized successfully");
            initialized = true;
            LevelPlay.OnInitSuccess -= HandleInitSuccess;
            LevelPlay.OnInitFailed -= HandleInitFailed;

            if (config == null) return;

            if (!string.IsNullOrEmpty(config.rewardedAdUnitId))
            {
                rewardedAd = new LevelPlayRewardedAd(config.rewardedAdUnitId);
                rewardedAd.OnAdLoaded += HandleRewardedLoaded;
                rewardedAd.OnAdLoadFailed += HandleRewardedLoadFailed;
                rewardedAd.OnAdDisplayFailed += HandleRewardedDisplayFailed;
                rewardedAd.OnAdRewarded += HandleRewardedEarned;
                rewardedAd.OnAdClosed += HandleRewardedClosed;
                rewardedAd.LoadAd();
            }

            if (!string.IsNullOrEmpty(config.interstitialAdUnitId))
            {
                interstitialAd = new LevelPlayInterstitialAd(config.interstitialAdUnitId);
                interstitialAd.OnAdLoaded += HandleInterstitialLoaded;
                interstitialAd.OnAdLoadFailed += HandleInterstitialLoadFailed;
                interstitialAd.OnAdDisplayed += HandleInterstitialDisplayed;
                interstitialAd.OnAdDisplayFailed += HandleInterstitialDisplayFailed;
                interstitialAd.OnAdClosed += HandleInterstitialClosed;
                interstitialAd.LoadAd();
            }
        }

        void HandleInitFailed(LevelPlayInitError error)
        {
            Debug.LogWarning("LevelPlay SDK init failed: " + (error != null ? error.ErrorMessage : "unknown error"));
            LevelPlay.OnInitSuccess -= HandleInitSuccess;
            LevelPlay.OnInitFailed -= HandleInitFailed;
        }

        // ---------- Rewarded ----------

        void HandleRewardedLoaded(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Rewarded loaded");
            StopRoutine(ref rewardedRetryRoutine);
        }

        void HandleRewardedLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Rewarded load failed: " + (error != null ? error.ErrorMessage : "unknown error"));
            if (rewardedRetryRoutine == null && gameObject.activeInHierarchy)
            {
                rewardedRetryRoutine = StartCoroutine(RetryLoadAfterDelay(5f, () =>
                {
                    rewardedRetryRoutine = null;
                    rewardedAd?.LoadAd();
                }));
            }
        }

        void HandleRewardedDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Rewarded display failed: " + (error != null ? error.ErrorMessage : "unknown error"));
            FinishRewarded(false);
        }

        void HandleRewardedEarned(LevelPlayAdInfo info, LevelPlayReward reward)
        {
            rewardEarned = true;
            // LevelPlay's Editor mock ad fires OnAdClosed right before OnAdRewarded on the same frame.
            if (closedPending)
            {
                FinishRewarded(true);
            }
        }

        void HandleRewardedClosed(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Rewarded closed");
            SetAdMuted(false);
            if (rewardEarned)
            {
                FinishRewarded(true);
                return;
            }

            // Wait one frame in case OnAdRewarded fires right after OnAdClosed (Editor mock ad order).
            closedPending = true;
            if (closeWaitRoutine != null) StopCoroutine(closeWaitRoutine);
            closeWaitRoutine = StartCoroutine(ResolveClosedNextFrame());
        }

        IEnumerator ResolveClosedNextFrame()
        {
            yield return null;
            closeWaitRoutine = null;
            if (pendingRewardedCallback != null)
            {
                FinishRewarded(rewardEarned);
            }
        }

        void FinishRewarded(bool success)
        {
            StopRoutine(ref closeWaitRoutine);
            SetAdMuted(false);
            closedPending = false;
            rewardEarned = false;

            Action<bool> callback = pendingRewardedCallback;
            pendingRewardedCallback = null;
            callback?.Invoke(success);

            rewardedAd?.LoadAd();
        }

        // ---------- Interstitial ----------

        void HandleInterstitialLoaded(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Interstitial loaded");
            StopRoutine(ref interstitialRetryRoutine);
        }

        void HandleInterstitialLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Interstitial load failed: " + (error != null ? error.ErrorMessage : "unknown error"));
            if (interstitialRetryRoutine == null && gameObject.activeInHierarchy)
            {
                interstitialRetryRoutine = StartCoroutine(RetryLoadAfterDelay(5f, () =>
                {
                    interstitialRetryRoutine = null;
                    interstitialAd?.LoadAd();
                }));
            }
        }

        void HandleInterstitialDisplayed(LevelPlayAdInfo info)
        {
            SetAdMuted(true);
        }

        void HandleInterstitialDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Interstitial display failed: " + (error != null ? error.ErrorMessage : "unknown error"));
            FinishInterstitial();
        }

        void HandleInterstitialClosed(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Interstitial closed");
            FinishInterstitial();
        }

        void FinishInterstitial()
        {
            SetAdMuted(false);

            Action callback = pendingInterstitialCallback;
            pendingInterstitialCallback = null;
            callback?.Invoke();

            // Preload the next interstitial after one closes or fails.
            interstitialAd?.LoadAd();
        }

        // ---------- Shared helpers ----------

        IEnumerator RetryLoadAfterDelay(float seconds, Action retryAction)
        {
            yield return new WaitForSecondsRealtime(seconds);
            retryAction?.Invoke();
        }

        void StopRoutine(ref Coroutine routine)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
        }

        void SetAdMuted(bool muted)
        {
            // Mute audio without changing Time.timeScale (Editor mock ads use scaled WaitForSeconds).
            AudioListener.pause = muted;
        }

        void OnDestroy()
        {
            SetAdMuted(false);
            LevelPlay.OnInitSuccess -= HandleInitSuccess;
            LevelPlay.OnInitFailed -= HandleInitFailed;

            if (rewardedAd != null)
            {
                rewardedAd.OnAdLoaded -= HandleRewardedLoaded;
                rewardedAd.OnAdLoadFailed -= HandleRewardedLoadFailed;
                rewardedAd.OnAdDisplayFailed -= HandleRewardedDisplayFailed;
                rewardedAd.OnAdRewarded -= HandleRewardedEarned;
                rewardedAd.OnAdClosed -= HandleRewardedClosed;
                rewardedAd.DestroyAd();
                rewardedAd = null;
            }

            if (interstitialAd != null)
            {
                interstitialAd.OnAdLoaded -= HandleInterstitialLoaded;
                interstitialAd.OnAdLoadFailed -= HandleInterstitialLoadFailed;
                interstitialAd.OnAdDisplayed -= HandleInterstitialDisplayed;
                interstitialAd.OnAdDisplayFailed -= HandleInterstitialDisplayFailed;
                interstitialAd.OnAdClosed -= HandleInterstitialClosed;
                interstitialAd.DestroyAd();
                interstitialAd = null;
            }
        }
#endif
    }
}
