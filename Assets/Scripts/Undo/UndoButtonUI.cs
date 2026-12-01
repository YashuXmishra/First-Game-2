using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BubbleShooter
{
    /// <summary>
    /// HUD button near the cannon showing "Undo (N)" and greying out when unavailable.
    /// </summary>
    public class UndoButtonUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Color enabledColor = new Color(0.22f, 0.55f, 0.96f, 1f);
        [SerializeField] private Color disabledColor = new Color(0.25f, 0.28f, 0.35f, 0.65f);

        public void Refresh(int remainingUndos, bool canInteract)
        {
            if (labelText != null)
            {
                labelText.text = $"Undo ({remainingUndos})";
            }

            if (button != null)
            {
                button.interactable = canInteract;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = canInteract ? enabledColor : disabledColor;
            }
        }
    }
}
