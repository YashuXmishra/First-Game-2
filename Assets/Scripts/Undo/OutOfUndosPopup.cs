using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BubbleShooter
{
    /// <summary>
    /// Popup shown when the player taps Undo with 0 undos remaining.
    /// </summary>
    public class OutOfUndosPopup : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button watchAdButton;
        [SerializeField] private Button cancelButton;

        private Action onWatchAd;
        private int undosPerAd = 3;

        private void Awake()
        {
            if (watchAdButton != null) watchAdButton.onClick.AddListener(() => onWatchAd?.Invoke());
            if (cancelButton != null) cancelButton.onClick.AddListener(Hide);
        }

        public void Show(int rewardCount, Action watchAdCallback)
        {
            undosPerAd = rewardCount;
            onWatchAd = watchAdCallback;
            if (messageText != null)
            {
                messageText.text = $"Out of undos.\nWatch an ad to get {undosPerAd} more?";
            }
            if (watchAdButton != null) watchAdButton.interactable = true;
            if (rootPanel != null) rootPanel.SetActive(true);
        }

        public void ShowComingSoon()
        {
            if (messageText != null)
            {
                messageText.text = "Coming soon!\nAds are not implemented yet.";
            }
        }

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }
    }
}
