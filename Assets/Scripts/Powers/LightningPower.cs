using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    public class LightningPower : PowerEffect
    {
        public override PowerType Type => PowerType.Lightning;
        public override string BannerTitle => "LIGHTNING!";
        public override Color AccentColor => new Color(0.98f, 0.90f, 0.25f);

        public override IEnumerator Execute(PowerContext ctx)
        {
            ctx.Audio?.PlayLightning();
            ctx.Effects?.TriggerScreenFlash(new Color(0.9f, 0.95f, 1f, 0.45f), 0.14f);

            // 1. Collect the entire hit column (same world X within half a bubble diameter)
            List<Vector2Int> targets = new List<Vector2Int>();
            HashSet<Vector2Int> targetSet = new HashSet<Vector2Int>();
            float hitX = ctx.HitWorldPos.x;
            float colTolerance = ctx.Config.bubbleRadius * 1.15f;

            foreach (Vector2Int cell in ctx.Grid.GetAllOccupiedCells())
            {
                Vector3 pos = ctx.Grid.CellToWorld(cell.x, cell.y);
                if (Mathf.Abs(pos.x - hitX) <= colTolerance)
                {
                    targets.Add(cell);
                    targetSet.Add(cell);
                }
            }

            // Render main vertical bolt from top of board down through the column
            Vector3 topStart = new Vector3(hitX, ctx.Config.topY + 0.5f, 0f);
            Vector3 bottomEnd = new Vector3(hitX, ctx.Grid.CurrentDangerLineY + 0.3f, 0f);
            ctx.Effects?.SpawnJaggedBolt(topStart, bottomEnd, 0.28f);

            // 2. Chain-lightning: jump to 4-6 nearby bubbles outside the column
            int chainJumps = Random.Range(ctx.Config.lightningChainMin, ctx.Config.lightningChainMax + 1);
            Vector3 currentPos = ctx.HitWorldPos;
            List<Vector2Int> chained = new List<Vector2Int>();

            for (int j = 0; j < chainJumps; j++)
            {
                Vector2Int bestCell = new Vector2Int(-1, -1);
                float bestDistSq = float.MaxValue;

                foreach (Vector2Int cell in ctx.Grid.GetAllOccupiedCells())
                {
                    if (targetSet.Contains(cell)) continue;
                    Vector3 p = ctx.Grid.CellToWorld(cell.x, cell.y);
                    float dSq = (p - currentPos).sqrMagnitude;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestCell = cell;
                    }
                }

                if (bestCell.x < 0) break;
                targetSet.Add(bestCell);
                chained.Add(bestCell);

                Vector3 nextPos = ctx.Grid.CellToWorld(bestCell.x, bestCell.y);
                ctx.Effects?.SpawnJaggedBolt(currentPos, nextPos, 0.25f);
                currentPos = nextPos;
            }

            targets.AddRange(chained);

            // 3. Briefly flash each targeted bubble white before popping
            foreach (Vector2Int cell in targets)
            {
                Bubble b = ctx.Grid.Get(cell.x, cell.y);
                b?.FlashWhite(0.12f);
            }

            yield return new WaitForSeconds(0.12f);

            int destroyed = 0;
            foreach (Vector2Int cell in targets)
            {
                Bubble b = ctx.Grid.Get(cell.x, cell.y);
                if (b == null) continue;

                // Stone and Locked bubbles both take lightning damage
                if (b.Obstacle == ObstacleType.Stone && !b.ApplyHitDamage(new Color(0.28f, 0.30f, 0.34f)))
                {
                    continue;
                }

                ctx.Grid.RemoveAt(cell.x, cell.y);
                if (b.Obstacle == ObstacleType.BombTrap) ctx.BombTrapTriggered = true;
                ctx.Effects?.SpawnPopBurst(b.transform.position, AccentColor, 14);
                Destroy(b.gameObject);
                destroyed++;
            }

            ctx.DestroyedCount = destroyed;
            int rawScore = destroyed * ctx.Config.lightningPointsPerBubble + chained.Count * ctx.Config.lightningChainBonus;
            ctx.ScoreEarned = rawScore;
            ctx.Effects?.TriggerShake(Mathf.Clamp(0.22f + destroyed * 0.03f, 0.22f, 0.75f));
            ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.3f, $"{BannerTitle} +{rawScore}", AccentColor, 5.6f);
        }
    }
}
