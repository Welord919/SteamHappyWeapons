using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SteamHappyWeapons.Content.Tiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace SteamHappyWeapons.Content.Buffs
{
    // =============================================================
    // STEAM HAPPY PAINTING BUFF
    // =============================================================

    public class SteamHappyPaintingBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }
        public override bool PreDraw(
        SpriteBatch spriteBatch,
        int buffIndex,
        ref BuffDrawParams drawParams)
        {
            const float iconScale = 0.5f;

            // Draw the original 64x64 texture at half size.
            spriteBatch.Draw(
                drawParams.Texture,
                drawParams.Position,
                drawParams.SourceRectangle,
                drawParams.DrawColor,
                0f,
                Vector2.Zero,
                iconScale,
                SpriteEffects.None,
                0f
            );

            // Make the clickable area match the new 32x32 size.
            drawParams.MouseRectangle = new Rectangle(
                (int)drawParams.Position.X,
                (int)drawParams.Position.Y,
                32,
                32
            );

            // Prevent Terraria from drawing the original full-size icon.
            return false;
        }
    }


    // =============================================================
    // PAINTING PROXIMITY DETECTION
    // =============================================================

    public class SteamHappyPaintingPlayer : ModPlayer
    {
        private const int PaintingRange = 50;

        private const int ScanInterval = 10;

        private int scanTimer;
        private bool paintingNearby;

        public override void PreUpdateBuffs()
        {
            if (Player.dead)
            {
                paintingNearby = false;
                scanTimer = 0;
                return;
            }

            // Scan every 10 ticks instead of searching
            // 10,000 tiles every single update.
            if (scanTimer > 0)
            {
                scanTimer--;
            }
            else
            {
                paintingNearby = IsPaintingNearby();
                scanTimer = ScanInterval;
            }

            // Keep the buff refreshed while the player is nearby.
            if (paintingNearby)
            {
                Player.AddBuff(
                    ModContent.BuffType<SteamHappyPaintingBuff>(),
                    ScanInterval + 2
                );
            }
        }

        private bool IsPaintingNearby()
        {
            int paintingType =
                ModContent.TileType<SteamHappyPaintingTile>();

            float playerTileX = Player.Center.X / 16f;
            float playerTileY = Player.Center.Y / 16f;

            int centerX = (int)playerTileX;
            int centerY = (int)playerTileY;

            int minX = System.Math.Max(
                0,
                centerX - PaintingRange
            );

            int maxX = System.Math.Min(
                Main.maxTilesX - 1,
                centerX + PaintingRange
            );

            int minY = System.Math.Max(
                0,
                centerY - PaintingRange
            );

            int maxY = System.Math.Min(
                Main.maxTilesY - 1,
                centerY + PaintingRange
            );

            float maximumDistanceSquared =
                PaintingRange * PaintingRange;

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Tile tile = Framing.GetTileSafely(x, y);

                    if (!tile.HasTile ||
                        tile.TileType != paintingType)
                    {
                        continue;
                    }

                    // Measure distance to the painting tile.
                    float dx =
                        x + 0.5f - playerTileX;

                    float dy =
                        y + 0.5f - playerTileY;

                    if (dx * dx + dy * dy <=
                        maximumDistanceSquared)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }


    // =============================================================
    // STEAM HAPPY WEAPON BONUSES
    //
    // Applies to every damaging item belonging to this mod.
    //
    // Damage:      +25%
    // Attack speed: +25%
    // Knockback:   +25%
    // =============================================================

    public class SteamHappyPaintingGlobalItem : GlobalItem
    {
        private static bool IsSteamHappyWeapon(Item item)
        {
            return !item.IsAir &&
                   item.damage > 0 &&
                   item.ModItem != null &&
                   item.ModItem.Mod.Name == "SteamHappyWeapons";
        }

        private static bool HasPaintingBuff(Player player)
        {
            return player.HasBuff(
                ModContent.BuffType<SteamHappyPaintingBuff>()
            );
        }

        public override void ModifyWeaponDamage(
            Item item,
            Player player,
            ref StatModifier damage)
        {
            if (!IsSteamHappyWeapon(item) ||
                !HasPaintingBuff(player))
            {
                return;
            }

            damage *= 1.25f;
        }

        public override void ModifyWeaponKnockback(
            Item item,
            Player player,
            ref StatModifier knockback)
        {
            if (!IsSteamHappyWeapon(item) ||
                !HasPaintingBuff(player))
            {
                return;
            }

            knockback *= 1.25f;
        }

        public override float UseSpeedMultiplier(
            Item item,
            Player player)
        {
            if (!IsSteamHappyWeapon(item) ||
                !HasPaintingBuff(player))
            {
                return 1f;
            }

            // 1.25 means 25% faster item use.
            return 1.25f;
        }
    }
}