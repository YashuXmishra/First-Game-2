using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    public class RainbowPower : PowerEffect
    {
        public override PowerType Type => PowerType.Rainbow;
        public override string BannerTitle => "RAINBOW!";
        public override Color AccentColor => new Color(0.95f, 0.45f, 0.95f);

        public override IEnumerator Execute(PowerContext ctx)
        {
            ctx.Audio?.PlayRainbow();

            // Find the largest connected colour cluster touching the hit cell
            List<Vector2Int> bestCluster = new List<Vector2Int>();
            foreach (Vector2Int n in ctx.Grid.GetNeighbors(ctx.HitCell.x, ctx.HitCell.y))
            {
                Bubble nb = ctx.Grid.Get(n.x, n.y);
                if (nb == null || nb.Obstacle == ObstacleType.Stone || nb.Obstacle == ObstacleType.Locked) continue;

                List<Vector2Int> cluster = ctx.Grid.FindColorCluster(n.x, n.y, nb.ColorType);
                if (cluster.Count > bestCluster.Count)
                {
                    bestCluster = cluster;
                }
            }

            // Always remove the Rainbow bubble itself
            HashSet<Vector2Int> toPop = new HashSet<Vector2Int>(bestCluster) { ctx.HitCell };

            int destroyed = 0;
            foreach (Vector2Int cell in toPop)
            {
                Bubble b = ctx.Grid.RemoveAt(cell.x, cell.y);
                if (b == null) continue;
                if (b.Obstacle == ObstacleType.BombTrap) ctx.BombTrapTriggered = true;
                ctx.Effects?.SpawnPopBurst(b.transform.position, ctx.Config.GetColor(b.ColorType), 14);
                Destroy(b.gameObject);
                destroyed++;
            }

            ctx.DestroyedCount = destroyed;
            int rawScore = Mathf.RoundToInt(destroyed * ctx.Config.popPoints * ctx.Config.rainbowBonusMultiplier);
            ctx.ScoreEarned = rawScore;
            ctx.Effects?.TriggerShake(0.32f);
            ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.3f, $"{BannerTitle} +{rawScore}", AccentColor, 5.6f);

            yield return null;
        }
    }
}
