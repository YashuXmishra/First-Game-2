using UnityEngine;

namespace BubbleShooter
{
    /// <summary>
    /// Manages the 10-level progression, LevelConfig assets, score targets,
    /// PlayerPrefs unlocks & best scores, and Endless Mode unlock after Level 10.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        private const string UnlockedLevelKey = "NebulaPop_UnlockedLevel";
        private const string BestLevelScorePrefix = "NebulaPop_LevelBest_";

        [SerializeField] private GameConfig config;
        [SerializeField] private LevelConfig[] levels;

        public int CurrentLevelIndex { get; private set; } // 0..9
        public bool IsEndlessMode { get; private set; }
        public int HighestUnlockedLevel { get; private set; } = 1;
        public int TotalLevels => levels != null ? levels.Length : 10;

        public LevelConfig CurrentLevel =>
            levels != null && CurrentLevelIndex >= 0 && CurrentLevelIndex < levels.Length
                ? levels[CurrentLevelIndex]
                : null;

        private void Awake()
        {
            HighestUnlockedLevel = Mathf.Clamp(PlayerPrefs.GetInt(UnlockedLevelKey, 1), 1, TotalLevels);
        }

        public void SelectLevel(int levelNumber)
        {
            IsEndlessMode = false;
            CurrentLevelIndex = Mathf.Clamp(levelNumber - 1, 0, TotalLevels - 1);
        }

        public void EnterEndlessMode()
        {
            IsEndlessMode = true;
        }

        public int GetTargetScoreForLevel(int levelNumber)
        {
            if (levels != null && levelNumber >= 1 && levelNumber <= levels.Length && levels[levelNumber - 1] != null)
            {
                return levels[levelNumber - 1].scoreTarget;
            }
            return levelNumber * config.scoreStepPerLevel;
        }

        public int GetCurrentTargetScore()
        {
            if (IsEndlessMode) return int.MaxValue;
            return GetTargetScoreForLevel(CurrentLevelIndex + 1);
        }

        public bool HasReachedTarget(int totalScore, int levelScore)
        {
            if (IsEndlessMode) return false;
            int relevant = config.useTotalScore ? totalScore : levelScore;
            return relevant >= GetCurrentTargetScore();
        }

        public float GetProgressRatio(int totalScore, int levelScore)
        {
            if (IsEndlessMode) return 1f;
            int target = GetCurrentTargetScore();
            if (target <= 0) return 1f;

            if (config.useTotalScore)
            {
                int prevTarget = CurrentLevelIndex * config.scoreStepPerLevel;
                return Mathf.Clamp01((float)(totalScore - prevTarget) / Mathf.Max(1, target - prevTarget));
            }

            return Mathf.Clamp01((float)levelScore / target);
        }

        public void RecordLevelWin(int levelNumber, int levelScore)
        {
            if (levelNumber >= HighestUnlockedLevel && levelNumber < TotalLevels)
            {
                HighestUnlockedLevel = levelNumber + 1;
                PlayerPrefs.SetInt(UnlockedLevelKey, HighestUnlockedLevel);
            }

            string key = BestLevelScorePrefix + levelNumber;
            int prevBest = PlayerPrefs.GetInt(key, 0);
            if (levelScore > prevBest)
            {
                PlayerPrefs.SetInt(key, levelScore);
            }
            PlayerPrefs.Save();
        }

        public int GetBestScoreForLevel(int levelNumber)
        {
            return PlayerPrefs.GetInt(BestLevelScorePrefix + levelNumber, 0);
        }

        public bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber <= HighestUnlockedLevel;
        }

        public bool IsFinalLevel => CurrentLevelIndex >= TotalLevels - 1;
    }
}
