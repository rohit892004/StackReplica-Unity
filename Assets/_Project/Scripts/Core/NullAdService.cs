using System;

namespace StackReplica
{
    /// <summary>
    /// Safe no-op fallback used when ads are disabled or fail to initialize.
    /// </summary>
    public class NullAdService : IAdService
    {
        public bool IsRewardedReady => false;
        public bool IsInterstitialReady => false;

        public void ShowRewarded(Action<bool> onDone)
        {
            onDone?.Invoke(false);
        }

        public void ShowInterstitial(Action onClosed)
        {
            onClosed?.Invoke();
        }
    }
}
