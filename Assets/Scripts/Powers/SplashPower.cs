using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    public class SplashPower : PowerEffect
    {
        public override PowerType Type => PowerType.Splash;
        public override string BannerTitle => "COLOUR SPLASH!";
        public override Color AccentColor => new Color(0.4f, 0.95f, 0.65f);

        public override IEnumerator Execute(PowerContext ctx)
        {
            ctx.Audio?.PlaySplash();

            float radiusSq = ctx.Config.splashRadius * ctx.Config.splashRadius;
            List<Vector2Int> inRadius = new List<Vector2Int>();
            Dictionary<BubbleColor, int> counts = new Dictionary<BubbleColor, int>();

            foreach (Vector2Int cell in ctx.Grid.GetAllOccupiedCells())
            {
                Bubble b = ctx.Grid.Get(cell.x, cell.y);
                if (b == null) continue;
                if ((b.transform.position - ctx.HitWorldPos).sqrMagnitude <= radiusSq)
                {
                    inRadius.Add(cell);
                    if (b.Obstacle == ObstacleType.None && b.Power == PowerType.None)
                    {
                        counts.TryGetValue(b.ColorType, out int c);
                        counts[b.ColorType] = c + 1;
                    }
                }
            }

            // Pick the most common nearby colour
            BubbleColor targetColor = ctx.ShotBubble != null ? ctx.ShotBubble.ColorType : BubbleColor.Red;
            int maxCount = -1;
            foreach (var kv in counts)
            {
                if (kv.Value > maxCount)
                {
                    maxCount = kv.Value;
                    targetColor = kv.Key;
                }
            }

            Color paintTint = ctx.Config.GetColor(targetColor);
            ctx.Effects?.SpawnShockwave(ctx.HitWorldPos, ctx.Config.splashRadius * 1.2f, paintTint);

            // Paint all normal bubbles in radius to targetColor (remove the splash bubble itself)
            ctx.Grid.RemoveAt(ctx.HitCell.x, ctx.HitCell.y);
            if (ctx.ShotBubble != null) Destroy(ctx.ShotBubble.gameObject);

            List<Vector2Int> paintedCells = new List<Vector2Int>();
            foreach (Vector2Int cell in inRadius)
            {
                Bubble b = ctx.Grid.Get(cell.x, cell.y);
                if (b == null || b.Obstacle != ObstacleType.None || b.Power != PowerType.None) continue;
                b.SetColor(targetColor, paintTint, ctx.Grid.GetSymbolFor(targetColor, PowerType.None, ObstacleType.None), ctx.Grid.ColorBlindMode);
                ctx.Effects?.SpawnPopBurst(b.transform.position, paintTint, 6);
                paintedCells.Add(cell);
            }

            yield return new WaitForSeconds(0.14f);

            // Immediately trigger a match check on the newly painted cluster
            HashSet<Vector2Int> toPop = new HashSet<Vector2Int>();
            foreach (Vector2Int cell in paintedCells)
            {
                if (toPop.Contains(cell)) continue;
                List<Vector2Int> cluster = ctx.Grid.FindColorCluster(cell.x, cell.y, targetColor);
                if (cluster.Count >= 3)
                {
                    foreach (Vector2Int c in cluster) toPop.Add(c);
                }
            }

            int destroyed = 0;
            foreach (Vector2Int cell in toPop)
            {
                Bubble b = ctx.Grid.RemoveAt(cell.x, cell.y);
                if (b == null) continue;
                if (b.Obstacle == ObstacleType.BombTrap) ctx.BombTrapTriggered = true;
                ctx.Effects?.SpawnPopBurst(b.transform.position, paintTint, 14);
                Destroy(b.gameObject);
                destroyed++;
            }

            ctx.DestroyedCount = destroyed;
            int rawScore = destroyed * ctx.Config.popPoints + ctx.Config.powerUpBonus;
            ctx.ScoreEarned = rawScore;
            ctx.Effects?.TriggerShake(0.35f);
            ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.3f, $"{BannerTitle} +{rawScore}", paintTint, 5.6f);
        }
    }
}
