using System.Collections;
using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Decides when to show an automatic interstitial ad on Game Over:
    /// every Nth game over, outside the cooldown window, and never right after
    /// a rewarded continue in the same run. Keeps ad timing out of GameManager/UI.
    /// </summary>
    public class AdScheduler : MonoBehaviour
    {
        [SerializeField] AdsConfig config;
        [SerializeField] GameManager game;
        [SerializeField] MonoBehaviour adServiceComponent;

        IAdService ads;
        int gameOverCount;
        float lastInterstitialTime = float.NegativeInfinity;
        bool continueUsedThisRun;
        Coroutine delayRoutine;

        void Awake()
        {
            if (config == null || game == null)
            {
                Debug.LogError("AdScheduler: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            ads = adServiceComponent as IAdService ?? new NullAdService();
        }

        void OnEnable()
        {
            if (game != null) game.StateChanged += HandleStateChanged;
        }

        void OnDisable()
        {
            if (game != null) game.StateChanged -= HandleStateChanged;
            CancelPending();
        }

        void HandleStateChanged(GameState state)
        {
            if (state == GameState.Menu)
            {
                continueUsedThisRun = false;
                CancelPending();
                return;
            }

            if (state == GameState.Playing)
            {
                // Entering Playing with CanContinue == false means ContinueRun() resumed this run.
                continueUsedThisRun = !game.CanContinue;
                CancelPending();
                return;
            }

            if (state != GameState.GameOver) return;

            gameOverCount++;

            if (continueUsedThisRun) return;
            int everyN = Mathf.Max(1, config.gameOversBetweenInterstitials);
            if (gameOverCount % everyN != 0) return;

            float cooldown = Mathf.Max(0f, config.minSecondsBetweenInterstitials);
            if (Time.realtimeSinceStartup - lastInterstitialTime < cooldown) return;
            if (ads == null || !ads.IsInterstitialReady) return;

            CancelPending();
            // Block Game Over taps/buttons immediately so a late tap cannot hit Continue before the interstitial opens.
            game.SetInputBlocked(true);
            delayRoutine = StartCoroutine(ShowAfterDelay());
        }

        IEnumerator ShowAfterDelay()
        {
            float delay = Mathf.Max(0f, config.interstitialDelaySeconds);
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            delayRoutine = null;

            // Only show if still on Game Over and an interstitial is actually ready.
            if (game.State != GameState.GameOver || ads == null || !ads.IsInterstitialReady)
            {
                game.SetInputBlocked(false);
                yield break;
            }

            Debug.Log($"[Ads] Showing interstitial (game over #{gameOverCount})");
            ads.ShowInterstitial(() =>
            {
                lastInterstitialTime = Time.realtimeSinceStartup;
                game.SetInputBlocked(false);
            });
        }

        void CancelPending()
        {
            if (delayRoutine != null)
            {
                StopCoroutine(delayRoutine);
                delayRoutine = null;
            }
            if (game != null) game.SetInputBlocked(false);
        }
    }
}
