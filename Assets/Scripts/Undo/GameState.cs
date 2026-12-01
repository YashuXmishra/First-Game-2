using System;

namespace BubbleShooter
{
    /// <summary>
    /// Central runtime state for a play session, making snapshot capture & restore clean.
    /// </summary>
    [Serializable]
    public class GameState
    {
        public GameMode CurrentMode = GameMode.Normal;
        public int Score;
        public int LevelScore;
        public int Combo;
        public int BestCombo = 1;
        public int Pressure;
        public int RushCount;
        public int FreezeShotsRemaining;
        public float SurvivalTime;
        public float LevelTime;
        public float RushPendingTimer;
        public int CurrentLevelIndex;
        public bool IsEndlessMode;
        public bool InDangerZone;

        public GameState Clone()
        {
            return (GameState)MemberwiseClone();
        }

        public void CopyFrom(GameState other)
        {
            CurrentMode = other.CurrentMode;
            Score = other.Score;
            LevelScore = other.LevelScore;
            Combo = other.Combo;
            BestCombo = other.BestCombo;
            Pressure = other.Pressure;
            RushCount = other.RushCount;
            FreezeShotsRemaining = other.FreezeShotsRemaining;
            SurvivalTime = other.SurvivalTime;
            LevelTime = other.LevelTime;
            RushPendingTimer = other.RushPendingTimer;
            CurrentLevelIndex = other.CurrentLevelIndex;
            IsEndlessMode = other.IsEndlessMode;
            InDangerZone = other.InDangerZone;
        }
    }
}
