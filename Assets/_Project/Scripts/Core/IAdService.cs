using System;

namespace StackReplica
{
    /// <summary>
    /// Ad SDK abstraction. Gameplay talks only to this interface so missing
    /// or failed ad SDKs never block the game.
    /// </summary>
    public interface IAdService
    {
        bool IsRewardedReady { get; }
        bool IsInterstitialReady { get; }
        void ShowRewarded(Action<bool> onDone);
        void ShowInterstitial(Action onClosed);
    }
}
