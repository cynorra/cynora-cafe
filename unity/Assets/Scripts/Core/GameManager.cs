using System;
using UnityEngine;

namespace TarlaKafe.Core
{
    /// <summary>
    /// Central game state controller for Tarla & Kafe (Unity 2D).
    /// Drives Farm planting/watering/harvesting, Kitchen crafting, Cafe customer memory, and Investments.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; }
        public CropId SelectedSeed { get; set; } = CropId.Wheat;

        public event Action OnStateChanged;
        public event Action<int, CropId> OnCropHarvested;
        public event Action<CharacterId, int, int> OnCustomerServed;
        public event Action<int> OnStarLevelUp;
        public event Action<string> OnStatusMessage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            State = LocalSaveManager.Load();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && State != null) LocalSaveManager.Save(State);
        }

        private void OnApplicationQuit()
        {
            if (State != null) LocalSaveManager.Save(State);
        }

        public static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public int GetCropCount(CropId id)
        {
            var e = State.Crops.Find(x => x.Key == id.ToString());
            return e != null ? e.Count : 0;
        }

        public int GetRecipeCount(RecipeId id)
        {
            var e = State.Recipes.Find(x => x.Key == id.ToString());
            return e != null ? e.Count : 0;
        }

        private void AddCrop(CropId id, int delta)
        {
            var e = State.Crops.Find(x => x.Key == id.ToString());
            if (e == null)
            {
                e = new InventoryEntry { Key = id.ToString(), Count = 0 };
                State.Crops.Add(e);
            }
            e.Count = Mathf.Max(0, e.Count + delta);
        }

        private void AddRecipe(RecipeId id, int delta)
        {
            var e = State.Recipes.Find(x => x.Key == id.ToString());
            if (e == null)
            {
                e = new InventoryEntry { Key = id.ToString(), Count = 0 };
                State.Recipes.Add(e);
            }
            e.Count = Mathf.Max(0, e.Count + delta);
        }

        public bool PlantPlot(int plotIndex, CropId cropId)
        {
            if (plotIndex < 0 || plotIndex >= State.FarmPlots.Count) return false;
            var plot = State.FarmPlots[plotIndex];
            if (plot.IsPlanted) return false;

            var def = EconomyCatalog.GetCrop(cropId);
            if (def.UnlockStar > State.StarLevel)
            {
                EmitStatus(State.IsTurkish ? $"{def.NameTr} Yıldız {def.UnlockStar}'de açılır" : $"{def.NameEn} unlocks at Star {def.UnlockStar}");
                return false;
            }
            if (State.Coins < def.SeedCostCoins)
            {
                EmitStatus(State.IsTurkish ? $"{def.SeedCostCoins} altın gerekli" : $"Need {def.SeedCostCoins} coins");
                return false;
            }

            State.Coins -= def.SeedCostCoins;
            float speedFactor = Mathf.Max(0.55f, 1f - (State.WateringLevel - 1) * 0.12f);
            plot.IsPlanted = true;
            plot.Crop = cropId;
            plot.PlantedAtUnixMs = NowMs;
            plot.DurationMs = (long)(def.DurationSeconds * 1000L * speedFactor);
            plot.Watered = false;

            EmitStatus(State.IsTurkish ? $"{def.NameTr} ekildi!" : $"Planted {def.NameEn}!");
            SaveAndNotify();
            return true;
        }

        public bool WaterPlot(int plotIndex)
        {
            if (plotIndex < 0 || plotIndex >= State.FarmPlots.Count) return false;
            var plot = State.FarmPlots[plotIndex];
            if (!plot.IsPlanted || plot.Watered || plot.IsReady(NowMs)) return false;

            long rem = plot.RemainingMs(NowMs);
            plot.DurationMs = Math.Max(1000L, plot.DurationMs - (long)(rem * 0.25));
            plot.Watered = true;
            EmitStatus(State.IsTurkish ? "Sulandı! Büyüme %25 hızlandı" : "Watered! 25% faster growth");
            SaveAndNotify();
            return true;
        }

        public bool HarvestPlot(int plotIndex)
        {
            if (plotIndex < 0 || plotIndex >= State.FarmPlots.Count) return false;
            var plot = State.FarmPlots[plotIndex];
            if (!plot.IsReady(NowMs)) return false;

            var def = EconomyCatalog.GetCrop(plot.Crop);
            AddCrop(plot.Crop, def.YieldPerHarvest);
            plot.IsPlanted = false;
            plot.Watered = false;

            AddXp(8);
            OnCropHarvested?.Invoke(plotIndex, def.Id);
            EmitStatus(State.IsTurkish ? $"+{def.YieldPerHarvest} {def.NameTr} hasat edildi!" : $"Harvested +{def.YieldPerHarvest} {def.NameEn}!");
            SaveAndNotify();
            return true;
        }

        public bool CookRecipe(RecipeId recipeId)
        {
            var def = EconomyCatalog.GetRecipe(recipeId);
            if (def.UnlockStar > State.StarLevel) return false;

            foreach (var kv in def.CropIngredients)
                if (GetCropCount(kv.Key) < kv.Value) return false;
            foreach (var kv in def.RecipeIngredients)
                if (GetRecipeCount(kv.Key) < kv.Value) return false;

            foreach (var kv in def.CropIngredients) AddCrop(kv.Key, -kv.Value);
            foreach (var kv in def.RecipeIngredients) AddRecipe(kv.Key, -kv.Value);
            AddRecipe(recipeId, 1);
            AddXp(12);

            EmitStatus(State.IsTurkish ? $"{def.NameTr} pişirildi!" : $"Cooked {def.NameEn}!");
            SaveAndNotify();
            return true;
        }

        public bool ServeCustomer(CharacterId charId, RecipeId recipeId, int bonusTip = 4)
        {
            if (GetRecipeCount(recipeId) < 1)
            {
                var r = EconomyCatalog.GetRecipe(recipeId);
                EmitStatus(State.IsTurkish ? $"Önce {r.NameTr} pişir!" : $"Cook {r.NameEn} first!");
                return false;
            }

            AddRecipe(recipeId, -1);
            var def = EconomyCatalog.GetRecipe(recipeId);
            int tip = Mathf.Max(2, (State.Reputation / 20) + (State.DecorScore / 2) + bonusTip);
            int total = def.SellCoins + tip;

            State.Coins += total;
            State.TotalOrdersServed += 1;
            State.Reputation = Mathf.Clamp(State.Reputation + 2, 0, 100);

            var mem = GetOrCreateMemory(charId);
            mem.Visits += 1;
            mem.RelationshipLevel = 1 + (mem.Visits / 3);
            mem.LastOrders.Add(recipeId.ToString());
            if (mem.LastOrders.Count > 3) mem.LastOrders.RemoveAt(0);
            mem.OneLineMemory = State.IsTurkish
                ? $"{mem.Visits}. ziyaretinde {def.NameTr} çok beğendi."
                : $"Loved the {def.NameEn} on visit #{mem.Visits}.";

            AddXp(18);
            OnCustomerServed?.Invoke(charId, total, tip);
            EmitStatus(State.IsTurkish ? $"+{total} altın (+{tip} bahşiş)!" : $"+{total} coins (+{tip} tip)!");
            SaveAndNotify();
            return true;
        }

        public CustomerMemoryData GetOrCreateMemory(CharacterId id)
        {
            var mem = State.Memories.Find(m => m.Character == id);
            if (mem == null)
            {
                mem = new CustomerMemoryData { Character = id };
                State.Memories.Add(mem);
            }
            return mem;
        }

        public string BuildCustomerDialogue(CharacterId id, RecipeId orderRecipe)
        {
            var card = CharacterCatalog.Get(id);
            var mem = GetOrCreateMemory(id);
            var rDef = EconomyCatalog.GetRecipe(orderRecipe);
            string rName = State.IsTurkish ? rDef.NameTr : rDef.NameEn;

            if (mem.Visits > 0 && mem.LastOrders.Count > 0)
            {
                string lastKey = mem.LastOrders[mem.LastOrders.Count - 1];
                if (Enum.TryParse(lastKey, out RecipeId lastId))
                {
                    var lastDef = EconomyCatalog.GetRecipe(lastId);
                    string lastName = State.IsTurkish ? lastDef.NameTr : lastDef.NameEn;
                    return State.IsTurkish
                        ? $"Geçen seferki {lastName} harikaydı! Bugün bir {rName} alayım."
                        : $"That {lastName} last time was great! Could I get a {rName} today?";
                }
            }

            var templates = State.IsTurkish ? card.TemplatesTr : card.TemplatesEn;
            return templates[mem.Visits % templates.Length].Replace("{recipe}", rName);
        }

        public void AddGems(int amount)
        {
            State.Gems += amount;
            SaveAndNotify();
        }

        private void AddXp(int amount)
        {
            State.Xp += amount;
            while (State.Xp >= EconomyCatalog.XpThresholdForStar(State.StarLevel + 1))
            {
                State.StarLevel += 1;
                if (State.StarLevel >= 3 && State.MenuSlots < 3) State.MenuSlots = 3;
                OnStarLevelUp?.Invoke(State.StarLevel);
            }
        }

        private void EmitStatus(string msg) => OnStatusMessage?.Invoke(msg);

        private void SaveAndNotify()
        {
            LocalSaveManager.Save(State);
            OnStateChanged?.Invoke();
        }
    }
}
