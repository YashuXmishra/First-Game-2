using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    public class CapturePower : PowerEffect
    {
        [SerializeField] private GameObject captureSpherePrefab;

        public override PowerType Type => PowerType.Capture;
        public override string BannerTitle => "MEGA BUBBLE!";
        public override Color AccentColor => new Color(0.35f, 0.85f, 1f);

        public override IEnumerator Execute(PowerContext ctx)
        {
            ctx.Audio?.PlayCapture();

            GameObject sphere = captureSpherePrefab != null
                ? Instantiate(captureSpherePrefab, ctx.HitWorldPos, Quaternion.identity)
                : null;

            float duration = ctx.Config.captureDuration;
            float maxRadius = ctx.Config.captureRadius;
            float radiusSq = maxRadius * maxRadius;

            // Collect all bubbles inside captureRadius (including obstacles except Locked)
            List<Bubble> captured = new List<Bubble>();
            foreach (Vector2Int cell in ctx.Grid.GetAllOccupiedCells())
            {
                Bubble b = ctx.Grid.Get(cell.x, cell.y);
                if (b == null || b.Obstacle == ObstacleType.Locked) continue;

                if ((b.transform.position - ctx.HitWorldPos).sqrMagnitude <= radiusSq)
                {
                    ctx.Grid.RemoveAt(cell.x, cell.y);
                    b.SetColliderEnabled(false);
                    if (b.Obstacle == ObstacleType.BombTrap) ctx.BombTrapTriggered = true;
                    captured.Add(b);
                }
            }

            // Expand & wobble the giant soap bubble while sucking trapped bubbles toward its centre
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);

                if (sphere != null)
                {
                    float curDiameter = Mathf.Lerp(0.4f, maxRadius * 2f, ease);
                    float wobbleX = 1f + Mathf.Sin(elapsed * 18f) * 0.08f;
                    float wobbleY = 1f + Mathf.Cos(elapsed * 16f) * 0.08f;
                    sphere.transform.localScale = new Vector3(curDiameter * wobbleX, curDiameter * wobbleY, 1f);
                }

                for (int i = 0; i < captured.Count; i++)
                {
                    Bubble cb = captured[i];
                    if (cb == null) continue;
                    Vector3 swirlOffset = new Vector3(
                        Mathf.Cos(elapsed * 5f + i) * 0.35f * (1f - t * 0.4f),
                        Mathf.Sin(elapsed * 5f + i) * 0.35f * (1f - t * 0.4f),
                        0f
                    );
                    cb.transform.position = Vector3.Lerp(cb.transform.position, ctx.HitWorldPos + swirlOffset, Time.deltaTime * 6f);
                    cb.transform.Rotate(0f, 0f, 180f * Time.deltaTime);
                }

                yield return null;
            }

            if (sphere != null) Destroy(sphere);

            // Pop all captured bubbles in a giant burst
            int count = 0;
            foreach (Bubble cb in captured)
            {
                if (cb == null) continue;
                ctx.Effects?.SpawnPopBurst(cb.transform.position, ctx.Config.GetColor(cb.ColorType), 12);
                Destroy(cb.gameObject);
                count++;
            }

            ctx.Effects?.SpawnShockwave(ctx.HitWorldPos, maxRadius * 1.5f, AccentColor);

            // Escalating per-bubble value: 200 + (count - 1) * escalation
            int perBubble = ctx.Config.capturePointsPerBubble + Mathf.Max(0, count - 1) * ctx.Config.captureEscalationPerBubble;
            int rawScore = count * perBubble;

            ctx.DestroyedCount = count;
            ctx.ScoreEarned = rawScore;
            ctx.Effects?.TriggerShake(Mathf.Clamp(0.3f + count * 0.04f, 0.3f, 0.85f));
            ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.3f, $"{BannerTitle} +{rawScore}", AccentColor, 5.8f);
            if (count >= 8)
            {
                ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.95f, "MASSIVE!", Color.yellow, 6.2f);
            }
        }
    }
}
