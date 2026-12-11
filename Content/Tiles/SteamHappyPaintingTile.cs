using Microsoft.Xna.Framework;

using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

using SteamHappyWeapons.Content.Items;

namespace SteamHappyWeapons.Content.Tiles
{
    public class SteamHappyPaintingTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;

            Main.tileNoAttach[Type] = true;

            // Wall-hanging painting.
            TileObjectData.newTile.CopyFrom(
                TileObjectData.Style3x3Wall
            );

            // 5 x 5 dimensions.
            TileObjectData.newTile.Width = 5;
            TileObjectData.newTile.Height = 5;

            // Bottom-center placement origin.
            TileObjectData.newTile.Origin =
                new Point16(2, 4);

            TileObjectData.newTile.CoordinateHeights =
                new int[]
                {
                    16,
                    16,
                    16,
                    16,
                    16
                };

            TileObjectData.addTile(Type);

            AddMapEntry(
                new Color(255, 200, 75),
                CreateMapEntryName()
            );

            DustType = DustID.WoodFurniture;
        }

        public override void KillMultiTile(
            int i,
            int j,
            int frameX,
            int frameY)
        {
            Item.NewItem(
                new EntitySource_TileBreak(i, j),
                i * 16,
                j * 16,
                5 * 16,
                5 * 16,
                ModContent.ItemType<SteamHappyPainting>()
            );
        }
    }
}