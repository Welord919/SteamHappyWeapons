using SteamHappyWeapons.Content.Tiles;

using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace SteamHappyWeapons.Content.Items
{
    public class SteamHappyPainting : ModItem
    {
        public override void AddRecipes()
        {
            Recipe recipe = CreateRecipe();
            recipe.AddIngredient(ItemID.GoldBar, 25);
            recipe.AddIngredient(ItemID.Topaz, 10);
            recipe.AddIngredient(ItemID.Wood, 40);
            recipe.AddTile(TileID.WorkBenches);
            recipe.Register();
        }
        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(
                ModContent.TileType<SteamHappyPaintingTile>()
            );

            Item.width = 32;
            Item.height = 32;

            Item.maxStack = 99;
            Item.value = Item.buyPrice(gold: 2);
            Item.rare = ItemRarityID.Green;
        }
    }
}