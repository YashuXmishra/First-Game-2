using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    public class BombPower : PowerEffect
    {
        public override PowerType Type => PowerType.Bomb;
        public override string BannerTitle => "BOMB!";
        public override Color AccentColor => new Color(1f, 0.45f, 0.15f);

        public override IEnumerator Execute(PowerContext ctx)
        {
            ctx.Audio?.PlayBomb();
            ctx.Effects?.SpawnShockwave(ctx.HitWorldPos, ctx.Config.bombRadius * 1.4f, AccentColor);
            ctx.Effects?.SpawnPopBurst(ctx.HitWorldPos, new Color(1f, 0.5f, 0.1f), 28);
            ctx.Effects?.SpawnPopBurst(ctx.HitWorldPos, new Color(0.35f, 0.35f, 0.38f), 18); // smoke

            float radiusSq = ctx.Config.bombRadius * ctx.Config.bombRadius;
            float pushRadiusSq = Mathf.Pow(ctx.Config.bombRadius * 1.85f, 2f);

            List<Vector2Int> toDestroy = new List<Vector2Int>();
            List<Bubble> pushTargets = new List<Bubble>();

            foreach (Vector2Int cell in ctx.Grid.GetAllOccupiedCells())
            {
                Bubble b = ctx.Grid.Get(cell.x, cell.y);
                if (b == null) continue;
                float dSq = (b.transform.position - ctx.HitWorldPos).sqrMagnitude;
                if (dSq <= radiusSq) toDestroy.Add(cell);
                else if (dSq <= pushRadiusSq) pushTargets.Add(b);
            }

            // Push nearby surviving bubbles outward briefly
            foreach (Bubble pb in pushTargets)
            {
                Vector2 dir = ((Vector2)(pb.transform.position - ctx.HitWorldPos)).normalized;
                pb.PushOutward(dir * 0.28f);
            }

            int destroyed = 0;
            foreach (Vector2Int cell in toDestroy)
            {
                Bubble b = ctx.Grid.Get(cell.x, cell.y);
                if (b == null) continue;

                // Stone takes 2 hits even from Bomb unless already cracked
                if (b.Obstacle == ObstacleType.Stone && !b.ApplyHitDamage(new Color(0.28f, 0.30f, 0.34f)))
                {
                    continue;
                }

                ctx.Grid.RemoveAt(cell.x, cell.y);
                if (b.Obstacle == ObstacleType.BombTrap) ctx.BombTrapTriggered = true;
                ctx.Effects?.SpawnPopBurst(b.transform.position, ctx.Config.GetColor(b.ColorType), 12);
                Destroy(b.gameObject);
                destroyed++;
            }

            ctx.DestroyedCount = destroyed;
            int rawScore = destroyed * ctx.Config.bombPointsPerBubble + ctx.Config.bombFlatBonus;
            if (destroyed >= ctx.Config.bombMegaThreshold)
            {
                rawScore *= 2;
                ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.9f, "MASSIVE!", Color.yellow, 6.2f);
            }

            ctx.ScoreEarned = rawScore;
            ctx.Effects?.TriggerShake(Mathf.Clamp(0.25f + destroyed * 0.04f, 0.25f, 0.85f));
            ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.3f, $"{BannerTitle} +{rawScore}", AccentColor, 5.6f);

            yield return null;
        }
    }
}
