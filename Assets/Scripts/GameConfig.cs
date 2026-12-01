using UnityEngine;

namespace BubbleShooter
{
    public enum BubbleColor
    {
        Red = 0,
        Yellow = 1,
        Blue = 2,
        Green = 3,
        Purple = 4,
        Orange = 5
    }

    public enum GameMode
    {
        Normal,
        Rush
    }

    /// <summary>
    /// Central tunable configuration for the Endless + Rush Mode Bubble Shooter.
    /// </summary>
    public class GameConfig : MonoBehaviour
    {
        [Header("Hex Grid Layout")]
        public int cols = 11;
        public float bubbleRadius = 0.42f;
        public float topY = 4.35f;
        public int initialRows = 5;

        [Header("Playfield Bounds (World Units)")]
        public float leftWallX = -4.65f;
        public float rightWallX = 4.65f;
        public float dangerLineY = -2.85f;
        public float cannonY = -4.05f;

        [Header("Shooting & Aiming")]
        public float shotSpeed = 16f;
        public float minAimAngleDeg = 12f;
        public float maxAimAngleDeg = 168f;
        public float aimStepLength = 0.28f;
        public int aimMaxPoints = 36;

        [Header("Endless Progression")]
        public int shotsPerNewRow = 5;
        public int minShotsPerNewRow = 3;
        public int initialColors = 3;
        public int maxColors = 6;
        public int colorRampScoreStep = 2500;
        public int dropRampScoreStep = 4500;
        public float timeRampSeconds = 45f;
        public float rowSlideDuration = 0.25f;
        public int dangerWarningRows = 2;
        [Range(0f, 0.25f)] public float powerUpSpawnChance = 0.055f;

        [Header("Rush Mode")]
        public int rushBubblesPerShot = 4;
        public int maxRushBubblesPerShot = 7;
        public int rushMaxRows = 4;
        public int rushScoreMultiplier = 2;
        public int rushClearBonus = 1000;
        public float rushPauseDuration = 1.0f;
        public float bubbleSpawnAnimDuration = 0.22f;

        [Header("Level Goals & Scoring")]
        public int scoreStepPerLevel = 50000;
        public bool useTotalScore = true;
        public int popPoints = 100;
        public int floatPoints = 200;
        public int powerUpBonus = 250;
        public float maxComboMultiplier = 5f;
        public string highScorePrefKey = "NebulaPop_Unity_HighScore";

        [Header("Power Bubbles (Random, Pity & Charge)")]
        [Range(0f, 1f)] public float powerChance = 0.12f;
        public int guaranteedPowerEvery = 15;
        public float chargePerPop = 0.04f;
        public float chargeComboBonus = 0.05f;
        public float powerSlowMoDuration = 0.3f;
        public float powerSlowMoScale = 0.35f;

        [Header("Power Selection Weights")]
        public int weightBomb = 25;
        public int weightLightning = 20;
        public int weightCapture = 20;
        public int weightRainbow = 15;
        public int weightSplash = 12;
        public int weightFreeze = 8;

        [Header("Power Effect Tuning")]
        public float bombRadius = 1.75f;
        public int bombPointsPerBubble = 150;
        public int bombFlatBonus = 300;
        public int bombMegaThreshold = 10;

        public int lightningChainMin = 4;
        public int lightningChainMax = 6;
        public int lightningPointsPerBubble = 120;
        public int lightningChainBonus = 100;

        public float captureRadius = 2.05f;
        public float captureDuration = 0.8f;
        public int capturePointsPerBubble = 200;
        public int captureEscalationPerBubble = 25;

        public float rainbowBonusMultiplier = 1.5f;
        public float splashRadius = 1.85f;
        public int freezeShots = 5;

        [Header("Undo & Ad Placeholder")]
        public int undoDepth = 1;
        public int maxUndos = 10;
        public bool undosPerLevel = false;
        public bool allowUndoOnGameOver = true;
        public int undosPerAd = 3;
        public bool debugGrantUndosWithoutAd = false;
        public float undoAnimDuration = 0.28f;
        public string remainingUndosPrefKey = "NebulaPop_RemainingUndos";

        [Header("Palette")]
        public Color[] palette = new Color[]
        {
            new Color(0.94f, 0.27f, 0.27f), // Red
            new Color(0.92f, 0.70f, 0.03f), // Yellow
            new Color(0.23f, 0.51f, 0.96f), // Blue
            new Color(0.13f, 0.77f, 0.37f), // Green
            new Color(0.66f, 0.33f, 0.97f), // Purple
            new Color(0.98f, 0.45f, 0.09f)  // Orange
        };

        public Color GetColor(BubbleColor c)
        {
            int idx = Mathf.Clamp((int)c, 0, palette.Length - 1);
            return palette[idx];
        }
    }
}
