using System.Collections.Generic;

namespace TarlaKafe.Core
{
    public class UpgradeDef
    {
        public UpgradeId Id;
        public bool Farm;
        public string NameEn, NameTr, DescEn, DescTr;
        public int Cost;
        public int MinStar = 1;
        public int Level, MaxLevel = 1;
        public bool Maxed => Level >= MaxLevel;
    }

    /// <summary>What coins can be spent on. Prices follow the original design.</summary>
    public static class Upgrades
    {
        public const int StartPlots = 4, MaxPlots = 8;
        public const int MaxWatering = 4;
        public const int StartStorage = 24, StorageStep = 10, MaxStorage = 84;
        public const int StartTables = 2, MaxTables = 4;

        public static List<UpgradeDef> All(GameState s)
        {
            int plots = s.FarmPlots.Count;
            int storageSteps = (s.StorageCapacity - StartStorage) / StorageStep;
            return new List<UpgradeDef>
            {
                new UpgradeDef
                {
                    Id = UpgradeId.FarmPlot, Farm = true, NameTr = "Yeni Parsel", NameEn = "New Plot",
                    DescTr = "Bir parsel daha ek", DescEn = "One more soil plot",
                    Cost = plots == 4 ? 80 : plots == 5 ? 140 : plots == 6 ? 220 : 320,
                    Level = plots - StartPlots, MaxLevel = MaxPlots - StartPlots
                },
                new UpgradeDef
                {
                    Id = UpgradeId.WateringCan, Farm = true, NameTr = "Sulama Sistemi", NameEn = "Watering System",
                    DescTr = "Ekinler %12 hızlı büyür", DescEn = "Crops grow 12% faster",
                    Cost = s.WateringLevel == 1 ? 90 : s.WateringLevel == 2 ? 180 : 300,
                    Level = s.WateringLevel - 1, MaxLevel = MaxWatering - 1
                },
                new UpgradeDef
                {
                    Id = UpgradeId.StorageExpansion, Farm = true, NameTr = "Büyük Depo", NameEn = "Bigger Storage",
                    DescTr = "+10 depo yeri", DescEn = "+10 storage space",
                    Cost = 70 + storageSteps * 70,
                    Level = storageSteps, MaxLevel = (MaxStorage - StartStorage) / StorageStep
                },
                new UpgradeDef
                {
                    Id = UpgradeId.CafeTable, NameTr = "Yeni Masa", NameEn = "New Table",
                    DescTr = "Bir müşteri daha", DescEn = "Seat one more customer",
                    Cost = s.CafeTables == 2 ? 120 : 260, MinStar = s.CafeTables >= 3 ? 4 : 1,
                    Level = s.CafeTables - StartTables, MaxLevel = MaxTables - StartTables
                },
                Decor(s, UpgradeId.DecorHerbShelf, "Bitki Rafı", "Herb Shelf", 65, 1, 2),
                Decor(s, UpgradeId.DecorFairyLights, "Peri Işıkları", "Fairy Lights", 110, 2, 3),
                Decor(s, UpgradeId.DecorWindowBench, "Pencere Sediri", "Window Bench", 175, 3, 4),
                Decor(s, UpgradeId.DecorCoffeeArt, "Kahve Posteri", "Coffee Poster", 240, 4, 5)
            };
        }

        public static int DecorPoints(UpgradeId id) =>
            id == UpgradeId.DecorHerbShelf ? 2 : id == UpgradeId.DecorFairyLights ? 3 : id == UpgradeId.DecorWindowBench ? 4 : 5;

        private static UpgradeDef Decor(GameState s, UpgradeId id, string tr, string en, int cost, int star, int points) =>
            new UpgradeDef
            {
                Id = id, NameTr = tr, NameEn = en, Cost = cost, MinStar = star,
                DescTr = $"+{points} dekor: daha çok bahşiş", DescEn = $"+{points} decor: bigger tips",
                Level = s.UnlockedDecor.Contains(id.ToString()) ? 1 : 0
            };
    }
}
