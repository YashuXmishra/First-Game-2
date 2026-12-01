using System.Collections;
using UnityEngine;

namespace BubbleShooter
{
    public class FreezePower : PowerEffect
    {
        public override PowerType Type => PowerType.Freeze;
        public override string BannerTitle => "FREEZE!";
        public override Color AccentColor => new Color(0.55f, 0.90f, 1f);

        public override IEnumerator Execute(PowerContext ctx)
        {
            ctx.Audio?.PlayFreeze();
            ctx.Effects?.SpawnShockwave(ctx.HitWorldPos, 3.2f, AccentColor);
            ctx.Effects?.SpawnPopBurst(ctx.HitWorldPos, AccentColor, 24);

            // Remove the Freeze projectile bubble itself from the grid
            ctx.Grid.RemoveAt(ctx.HitCell.x, ctx.HitCell.y);
            if (ctx.ShotBubble != null) Destroy(ctx.ShotBubble.gameObject);

            ctx.Game.ActivateFreeze(ctx.Config.freezeShots);
            ctx.ScoreEarned = ctx.Config.powerUpBonus;
            ctx.Effects?.SpawnFloatingScore(ctx.HitWorldPos + Vector3.up * 0.3f, $"{BannerTitle} {ctx.Config.freezeShots} SHOTS", AccentColor, 5.4f);

            yield return null;
        }
    }
}
