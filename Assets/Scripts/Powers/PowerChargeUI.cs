using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BubbleShooter
{
    /// <summary>
    /// Displays the Power Charge meter next to the cannon.
    /// </summary>
    public class PowerChargeUI : MonoBehaviour
    {
        [SerializeField] private Image fillImage;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Color chargingColor = new Color(0.22f, 0.74f, 0.97f, 1f);
        [SerializeField] private Color readyColor = new Color(0.98f, 0.80f, 0.15f, 1f);

        private bool isReady;

        public void UpdateCharge(float normalizedCharge, bool ready)
        {
            isReady = ready;
            if (fillImage != null)
            {
                fillImage.fillAmount = Mathf.Clamp01(normalizedCharge);
                fillImage.color = ready ? readyColor : chargingColor;
            }

            if (labelText != null)
            {
                labelText.text = ready ? "POWER READY!" : $"POWER {Mathf.RoundToInt(normalizedCharge * 100f)}%";
            }
        }

        private void Update()
        {
            if (!isReady || fillImage == null) return;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f);
            fillImage.color = readyColor * pulse;
        }
    }
}
