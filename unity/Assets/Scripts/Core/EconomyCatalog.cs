using System;
using System.Collections.Generic;

namespace TarlaKafe.Core
{
    public enum CropId
    {
        Wheat,
        Tomato,
        Strawberry,
        Egg,
        Milk,
        Coffee
    }

    public enum RecipeId
    {
        Bread,
        BlackCoffee,
        TomatoSoup,
        GrilledSandwich,
        Omelette,
        StrawberryLemonade,
        Latte,
        Milkshake,
        StrawberryTart
    }

    public enum UpgradeId
    {
        FarmPlot,
        WateringCan,
        StorageExpansion,
        CafeTable,
        DecorHerbShelf,
        DecorFairyLights,
        DecorWindowBench,
        DecorCoffeeArt
    }

    [Serializable]
    public class CropDef
    {
        public CropId Id;
        public string NameEn;
        public string NameTr;
        public int DurationSeconds;
        public int YieldPerHarvest;
        public int UnitValueCoins;
        public int SeedCostCoins;
        public int UnlockStar;
    }

    [Serializable]
    public class RecipeDef
    {
        public RecipeId Id;
        public string NameEn;
        public string NameTr;
        public Dictionary<CropId, int> CropIngredients = new Dictionary<CropId, int>();
        public Dictionary<RecipeId, int> RecipeIngredients = new Dictionary<RecipeId, int>();
        public int SellCoins;
        public int UnlockStar;
    }

    public static class EconomyCatalog
    {
        public const int MaxOfflineHours = 8;
        public const float SeasonalBonusMultiplier = 1.20f;
        public const int MaxDailyFreeGems = 6;
        public const int MaxDailyAiLines = 3;

        public static readonly List<CropDef> Crops = new List<CropDef>
        {
            new CropDef { Id = CropId.Wheat, NameEn = "Wheat", NameTr = "Buğday", DurationSeconds = 300, YieldPerHarvest = 2, UnitValueCoins = 4, SeedCostCoins = 0, UnlockStar = 1 },
            new CropDef { Id = CropId.Tomato, NameEn = "Tomato", NameTr = "Domates", DurationSeconds = 900, YieldPerHarvest = 2, UnitValueCoins = 10, SeedCostCoins = 4, UnlockStar = 1 },
            new CropDef { Id = CropId.Strawberry, NameEn = "Strawberry", NameTr = "Çilek", DurationSeconds = 1800, YieldPerHarvest = 2, UnitValueCoins = 18, SeedCostCoins = 8, UnlockStar = 2 },
            new CropDef { Id = CropId.Egg, NameEn = "Egg", NameTr = "Yumurta", DurationSeconds = 2700, YieldPerHarvest = 1, UnitValueCoins = 22, SeedCostCoins = 10, UnlockStar = 2 },
            new CropDef { Id = CropId.Milk, NameEn = "Milk", NameTr = "Süt", DurationSeconds = 3600, YieldPerHarvest = 1, UnitValueCoins = 30, SeedCostCoins = 14, UnlockStar = 3 },
            new CropDef { Id = CropId.Coffee, NameEn = "Coffee", NameTr = "Kahve", DurationSeconds = 14400, YieldPerHarvest = 3, UnitValueCoins = 20, SeedCostCoins = 16, UnlockStar = 3 }
        };

        public static readonly List<RecipeDef> Recipes = new List<RecipeDef>
        {
            new RecipeDef { Id = RecipeId.Bread, NameEn = "Bread", NameTr = "Ekmek", CropIngredients = new Dictionary<CropId, int> { { CropId.Wheat, 2 } }, SellCoins = 14, UnlockStar = 1 },
            new RecipeDef { Id = RecipeId.BlackCoffee, NameEn = "Black coffee", NameTr = "Sade kahve", CropIngredients = new Dictionary<CropId, int> { { CropId.Coffee, 1 } }, SellCoins = 38, UnlockStar = 3 },
            new RecipeDef { Id = RecipeId.TomatoSoup, NameEn = "Tomato soup", NameTr = "Domates çorbası", CropIngredients = new Dictionary<CropId, int> { { CropId.Tomato, 2 } }, SellCoins = 40, UnlockStar = 1 },
            new RecipeDef { Id = RecipeId.GrilledSandwich, NameEn = "Grilled sandwich", NameTr = "Tost", CropIngredients = new Dictionary<CropId, int> { { CropId.Tomato, 1 } }, RecipeIngredients = new Dictionary<RecipeId, int> { { RecipeId.Bread, 1 } }, SellCoins = 38, UnlockStar = 1 },
            new RecipeDef { Id = RecipeId.Omelette, NameEn = "Omelette", NameTr = "Omlet", CropIngredients = new Dictionary<CropId, int> { { CropId.Egg, 1 }, { CropId.Tomato, 1 } }, SellCoins = 48, UnlockStar = 2 },
            new RecipeDef { Id = RecipeId.StrawberryLemonade, NameEn = "Strawberry lemonade", NameTr = "Çilekli limonata", CropIngredients = new Dictionary<CropId, int> { { CropId.Strawberry, 2 } }, SellCoins = 60, UnlockStar = 2 },
            new RecipeDef { Id = RecipeId.Latte, NameEn = "Latte", NameTr = "Latte", CropIngredients = new Dictionary<CropId, int> { { CropId.Milk, 1 }, { CropId.Coffee, 1 } }, SellCoins = 80, UnlockStar = 3 },
            new RecipeDef { Id = RecipeId.Milkshake, NameEn = "Milkshake", NameTr = "Milkshake", CropIngredients = new Dictionary<CropId, int> { { CropId.Milk, 1 }, { CropId.Strawberry, 2 } }, SellCoins = 110, UnlockStar = 3 },
            new RecipeDef { Id = RecipeId.StrawberryTart, NameEn = "Strawberry tart", NameTr = "Çilekli tart", CropIngredients = new Dictionary<CropId, int> { { CropId.Strawberry, 2 }, { CropId.Egg, 1 } }, RecipeIngredients = new Dictionary<RecipeId, int> { { RecipeId.Bread, 1 } }, SellCoins = 130, UnlockStar = 4 }
        };

        public static CropDef GetCrop(CropId id) => Crops.Find(c => c.Id == id);
        public static RecipeDef GetRecipe(RecipeId id) => Recipes.Find(r => r.Id == id);

        /// <summary>True only if the recipe and everything it is made from is unlocked.</summary>
        public static bool IsRecipeAvailable(RecipeId id, int star)
        {
            var recipe = GetRecipe(id);
            if (recipe == null || recipe.UnlockStar > star) return false;
            foreach (var kv in recipe.CropIngredients)
                if (GetCrop(kv.Key).UnlockStar > star) return false;
            foreach (var kv in recipe.RecipeIngredients)
                if (!IsRecipeAvailable(kv.Key, star)) return false;
            return true;
        }

        public static int XpThresholdForStar(int star)
        {
            if (star <= 1) return 0;
            if (star == 2) return 60;
            if (star == 3) return 180;
            if (star == 4) return 400;
            return 400 + (star - 4) * 300;
        }
    }
}
