using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    /// <summary>
    /// Manages random Power Bubble selection, pity timer, charge meter,
    /// no-two-in-a-row rule, and executes PowerEffect subclasses.
    /// </summary>
    public class PowerManager : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private PowerChargeUI chargeUI;
        [SerializeField] private PowerEffect[] effects;

        private readonly Dictionary<PowerType, PowerEffect> effectMap = new Dictionary<PowerType, PowerEffect>();

        private int shotsSinceLastPower;
        private float charge; // 0..1
        private bool chargeReady;
        private PowerType lastGivenPower = PowerType.None;

        private void Awake()
        {
            effectMap.Clear();
            if (effects != null)
            {
                foreach (var eff in effects)
                {
                    if (eff != null && !effectMap.ContainsKey(eff.Type))
                    {
                        effectMap.Add(eff.Type, eff);
                    }
                }
            }
        }

        public void ResetState()
        {
            shotsSinceLastPower = 0;
            charge = 0f;
            chargeReady = false;
            lastGivenPower = PowerType.None;
            chargeUI?.UpdateCharge(0f, false);
        }

        public (int shotsSinceLastPower, float charge, bool chargeReady, PowerType lastGivenPower) ExportState()
        {
            return (shotsSinceLastPower, charge, chargeReady, lastGivenPower);
        }

        public void RestoreState(int shotsSince, float savedCharge, bool savedReady, PowerType savedLastPower)
        {
            shotsSinceLastPower = shotsSince;
            charge = savedCharge;
            chargeReady = savedReady;
            lastGivenPower = savedLastPower;
            chargeUI?.UpdateCharge(charge, chargeReady);
        }

        /// <summary>
        /// Called on pops to fill the Power Charge meter; combos fill it faster.
        /// </summary>
        public void AddCharge(int poppedCount, int combo)
        {
            if (chargeReady) return;
            float gain = config.chargePerPop * Mathf.Max(1, poppedCount) + Mathf.Max(0, combo - 1) * config.chargeComboBonus;
            charge = Mathf.Clamp01(charge + gain);
            if (charge >= 1f) chargeReady = true;
            chargeUI?.UpdateCharge(charge, chargeReady);
        }

        /// <summary>
        /// Determines whether the next cannon bubble should be a Power Bubble.
        /// Enforces: never two power bubbles in a row, charge meter ready, pity timer, and weighted roll.
        /// </summary>
        public PowerType RollNextCannonPower(bool nearDangerLine, float levelMultiplier)
        {
            // Never give two power bubbles in a row
            if (lastGivenPower != PowerType.None)
            {
                lastGivenPower = PowerType.None;
                shotsSinceLastPower++;
                return PowerType.None;
            }

            bool grantPower = false;

            if (chargeReady)
            {
                grantPower = true;
                chargeReady = false;
                charge = 0f;
                chargeUI?.UpdateCharge(0f, false);
            }
            else if (shotsSinceLastPower >= config.guaranteedPowerEvery)
            {
                grantPower = true;
            }
            else
            {
                float effectiveChance = Mathf.Clamp01(config.powerChance * levelMultiplier);
                if (Random.value < effectiveChance) grantPower = true;
            }

            if (!grantPower)
            {
                shotsSinceLastPower++;
                return PowerType.None;
            }

            shotsSinceLastPower = 0;
            PowerType picked = PickWeightedPower(nearDangerLine);
            lastGivenPower = picked;
            return picked;
        }

        public PowerType PickWeightedPower(bool nearDangerLine)
        {
            int wBomb = Mathf.Max(0, config.weightBomb);
            int wLight = Mathf.Max(0, config.weightLightning);
            int wCap = Mathf.Max(0, config.weightCapture);
            int wRain = Mathf.Max(0, config.weightRainbow);
            int wSplash = Mathf.Max(0, config.weightSplash);
            int wFreeze = nearDangerLine ? Mathf.Max(0, config.weightFreeze) : 0;

            int total = wBomb + wLight + wCap + wRain + wSplash + wFreeze;
            if (total <= 0) return PowerType.Bomb;

            int roll = Random.Range(0, total);
            if ((roll -= wBomb) < 0) return PowerType.Bomb;
            if ((roll -= wLight) < 0) return PowerType.Lightning;
            if ((roll -= wCap) < 0) return PowerType.Capture;
            if ((roll -= wRain) < 0) return PowerType.Rainbow;
            if ((roll -= wSplash) < 0) return PowerType.Splash;
            return PowerType.Freeze;
        }

        public PowerEffect GetEffect(PowerType type)
        {
            effectMap.TryGetValue(type, out var eff);
            return eff;
        }

        public IEnumerator ExecutePower(PowerType type, PowerContext ctx)
        {
            if (effectMap.TryGetValue(type, out var eff) && eff != null)
            {
                ctx.Effects?.TriggerSlowMotion(ctx.Config.powerSlowMoDuration, ctx.Config.powerSlowMoScale);
                yield return StartCoroutine(eff.Execute(ctx));
            }
        }
    }
}
