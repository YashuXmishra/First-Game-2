using System.Collections;
using UnityEngine;

namespace BubbleShooter
{
    public class PowerContext
    {
        public Vector2Int HitCell;
        public Vector3 HitWorldPos;
        public Bubble ShotBubble;
        public GameConfig Config;
        public GridManager Grid;
        public EffectsManager Effects;
        public AudioManager Audio;
        public GameManager Game;

        // Outputs populated by the PowerEffect
        public int ScoreEarned;
        public int DestroyedCount;
        public bool BombTrapTriggered;
    }

    /// <summary>
    /// Base class for all Power Bubble effects. Add new powers by subclassing PowerEffect.
    /// </summary>
    public abstract class PowerEffect : MonoBehaviour
    {
        public abstract PowerType Type { get; }
        public abstract string BannerTitle { get; }
        public abstract Color AccentColor { get; }

        public abstract IEnumerator Execute(PowerContext ctx);
    }
}
