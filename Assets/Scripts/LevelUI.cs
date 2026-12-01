using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BubbleShooter
{
    /// <summary>
    /// Controls the top Level Progress bar, Level Select buttons on the Start screen,
    /// the Level Complete overlay, and the final You Win overlay.
    /// </summary>
    public class LevelUI : MonoBehaviour
    {
        [Header("Top Progress Bar")]
        [SerializeField] private GameObject progressRoot;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Image progressFill;

        [Header("Level Select (Start Menu)")]
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private Color unlockedColor = new Color(0.22f, 0.55f, 0.96f, 1f);
        [SerializeField] private Color lockedColor = new Color(0.28f, 0.32f, 0.40f, 0.7f);

        [Header("Level Complete Overlay")]
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private TMP_Text levelCompleteTitle;
        [SerializeField] private TMP_Text lcScoreText;
        [SerializeField] private TMP_Text lcTimeText;
        [SerializeField] private TMP_Text lcBestComboText;

        [Header("You Win Overlay (After Level 10)")]
        [SerializeField] private GameObject youWinPanel;
        [SerializeField] private TMP_Text winTotalScoreText;
        [SerializeField] private TMP_Text winTotalTimeText;

        public void RefreshLevelSelect(LevelManager levelManager)
        {
            if (levelButtons == null || levelManager == null) return;

            for (int i = 0; i < levelButtons.Length; i++)
            {
                int lvl = i + 1;
                Button btn = levelButtons[i];
                if (btn == null) continue;

                bool unlocked = levelManager.IsLevelUnlocked(lvl);
                btn.interactable = unlocked;

                Image img = btn.GetComponent<Image>();
                if (img != null) img.color = unlocked ? unlockedColor : lockedColor;

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = unlocked ? $"{lvl}" : $"🔒{lvl}";
            }
        }

        public void UpdateProgress(LevelManager levelManager, int totalScore, int levelScore, bool useTotalScore)
        {
            if (progressRoot == null || levelManager == null) return;

            if (levelManager.IsEndlessMode)
            {
                if (progressText != null) progressText.text = $"ENDLESS MODE | {totalScore:N0}";
                if (progressFill != null) progressFill.fillAmount = 1f;
                return;
            }

            int lvl = levelManager.CurrentLevelIndex + 1;
            int current = useTotalScore ? totalScore : levelScore;
            int target = levelManager.GetCurrentTargetScore();

            if (progressText != null) progressText.text = $"Level {lvl} | {current:N0} / {target:N0}";
            if (progressFill != null) progressFill.fillAmount = levelManager.GetProgressRatio(totalScore, levelScore);
        }

        public void ShowLevelComplete(int levelNum, int levelScore, float timeTaken, int bestCombo)
        {
            HideOverlays();
            if (levelCompletePanel != null) levelCompletePanel.SetActive(true);
            if (levelCompleteTitle != null) levelCompleteTitle.text = $"LEVEL {levelNum} COMPLETE!";
            if (lcScoreText != null) lcScoreText.text = $"Score: {levelScore:N0}";
            if (lcTimeText != null) lcTimeText.text = $"Time: {FormatTime(timeTaken)}";
            if (lcBestComboText != null) lcBestComboText.text = $"Best Combo: x{1f + Mathf.Max(0, bestCombo - 1) * 0.5f:0.#}";
        }

        public void ShowYouWin(int totalScore, float totalTime)
        {
            HideOverlays();
            if (youWinPanel != null) youWinPanel.SetActive(true);
            if (winTotalScoreText != null) winTotalScoreText.text = $"Total Score: {totalScore:N0}";
            if (winTotalTimeText != null) winTotalTimeText.text = $"Total Time: {FormatTime(totalTime)}";
        }

        public void HideOverlays()
        {
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
            if (youWinPanel != null) youWinPanel.SetActive(false);
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
