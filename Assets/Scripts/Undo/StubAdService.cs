using System;
using UnityEngine;

namespace BubbleShooter
{
    /// <summary>
    /// Placeholder ad service. Logs "Ad not implemented yet" and calls onFailed,
    /// unless debugGrantUndosWithoutAd is enabled in the Editor.
    /// </summary>
    public class StubAdService : IAdService
    {
        private readonly GameConfig config;

        public StubAdService(GameConfig config)
        {
            this.config = config;
        }

        public void ShowRewardedAd(Action onRewarded, Action onFailed)
        {
            Debug.Log("Ad not implemented yet");

#if UNITY_EDITOR
            if (config != null && config.debugGrantUndosWithoutAd)
            {
                onRewarded?.Invoke();
                return;
            }
#endif
            onFailed?.Invoke();
        }
    }
}
