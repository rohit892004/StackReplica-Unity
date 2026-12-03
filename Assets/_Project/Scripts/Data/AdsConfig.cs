using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// LevelPlay credentials and ad frequency rules kept out of code.
    /// </summary>
    [CreateAssetMenu(fileName = "AdsConfig", menuName = "Stack Replica/Ads Config")]
    public class AdsConfig : ScriptableObject
    {
        [Header("LevelPlay (Android Test Mode)")]
        [Tooltip("LevelPlay Android App Key.")]
        public string androidAppKey = "2a24bd1a5";

        [Tooltip("LevelPlay Rewarded Ad Unit ID.")]
        public string rewardedAdUnitId = "6mjt3kim3jx1up52";

        [Tooltip("LevelPlay Interstitial Ad Unit ID (configured on AdsConfig.asset).")]
        public string interstitialAdUnitId;

        [Tooltip("Enables LevelPlay test suite metadata before LevelPlay.Init.")]
        public bool enableTestSuite = true;

        [Header("Interstitial rules")]
        [Tooltip("Show an interstitial after every Nth eligible game over.")]
        public int gameOversBetweenInterstitials = 3;

        [Tooltip("Minimum real-time seconds between two interstitials.")]
        public float minSecondsBetweenInterstitials = 60f;

        [Tooltip("Real-time delay after missing before showing the interstitial.")]
        public float interstitialDelaySeconds = 0.8f;
    }
}
