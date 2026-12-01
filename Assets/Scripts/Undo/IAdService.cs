using System;

namespace BubbleShooter
{
    /// <summary>
    /// Abstraction for rewarded ads. Swap StubAdService for a real SDK (LevelPlay / AdMob)
    /// in UndoManager with a single line.
    /// </summary>
    public interface IAdService
    {
        void ShowRewardedAd(Action onRewarded, Action onFailed);
    }
}
