using System;
using System.Collections.Generic;
using UnityEngine;

namespace TarlaKafe.Core
{
    [Serializable]
    public struct OfflineEarnings
    {
        public int Minutes;
        public int Customers;
        public int Coins;
        public CharacterId Visitor;
    }

    /// <summary>All game rules: farm, kitchen, cafe, upgrades, gems, offline income and the tutorial.</summary>
    public class GameManager : MonoBehaviour
    {
        public const int XpHarvest = 8, XpCook = 12, XpServe = 18;
        public const int TutorialSteps = 4, TutorialRewardCoins = 50, TutorialRewardGems = 2;
        public const int MinOfflineMinutes = 5;
        /// <summary>One passive customer per table in this many minutes; slower than playing on purpose.</summary>
        public const int OfflineMinutesPerCustomer = 60;

        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; }
        public CropId SelectedSeed { get; set; } = CropId.Wheat;
        public OfflineEarnings? PendingOffline => State.Offline.Coins > 0 ? State.Offline : (OfflineEarnings?)null;

        public event Action OnStateChanged;
        public event Action<int, CropId> OnCropHarvested;
        public event Action<CharacterId, int, int> OnCustomerServed;
        public event Action<int> OnStarLevelUp;
        public event Action<string> OnStatusMessage;
        public event Action OnTutorialFinished;
        public event Action OnProgressReset;

        private long _pausedAt;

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
            EnsureDefaults();
            CollectOffline(State.LastSavedUnixMs);
        }

        private void EnsureDefaults()
        {
            while (State.FarmPlots.Count < Upgrades.StartPlots)
                State.FarmPlots.Add(new FarmPlotData { Index = State.FarmPlots.Count });
            State.StorageCapacity = Mathf.Max(State.StorageCapacity, Upgrades.StartStorage);
            State.WateringLevel = Mathf.Max(State.WateringLevel, 1);
            State.CafeTables = Mathf.Clamp(State.CafeTables, Upgrades.StartTables, Upgrades.MaxTables);
            State.StarLevel = Mathf.Max(State.StarLevel, 1);
            State.MenuSlots = State.StarLevel >= 3 ? 3 : 2;
            if (State.ActiveMenu.Count == 0)
            {
                State.ActiveMenu.Add(RecipeId.Bread.ToString());
                State.ActiveMenu.Add(RecipeId.GrilledSandwich.ToString());
            }
            EnsureDailyQuests();
        }

        private void OnApplicationPause(bool paused)
        {
            if (State == null) return;
            if (paused)
            {
                _pausedAt = NowMs;
                LocalSaveManager.Save(State);
            }
            else if (_pausedAt > 0)
            {
                CollectOffline(_pausedAt);
                OnStateChanged?.Invoke();
            }
        }

        private void OnApplicationQuit()
        {
            if (State != null) LocalSaveManager.Save(State);
        }

        public static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        /// <summary>Day number on the player's own calendar, so daily limits reset at local midnight.</summary>
        private static long Today => (long)(DateTime.Now.Date - DateTime.UnixEpoch).TotalDays;

        public string Text(string tr, string en) => State.IsTurkish ? tr : en;

        // ---------- inventory ----------

        public int GetCropCount(CropId id) => Count(State.Crops, id.ToString());
        public int GetRecipeCount(RecipeId id) => Count(State.Recipes, id.ToString());

        private static int Count(List<InventoryEntry> list, string key)
        {
            var e = list.Find(x => x.Key == key);
            return e != null ? e.Count : 0;
        }

        private static void Add(List<InventoryEntry> list, string key, int delta)
        {
            var e = list.Find(x => x.Key == key);
            if (e == null) list.Add(e = new InventoryEntry { Key = key });
            e.Count = Mathf.Max(0, e.Count + delta);
        }

        public int StoredItems
        {
            get
            {
                int total = 0;
                foreach (var e in State.Crops) total += e.Count;
                foreach (var e in State.Recipes) total += e.Count;
                return total;
            }
        }

        // ---------- farm ----------

        public bool PlantPlot(int plotIndex, CropId cropId)
        {
            if (plotIndex < 0 || plotIndex >= State.FarmPlots.Count) return false;
            var plot = State.FarmPlots[plotIndex];
            if (plot.IsPlanted) return false;

            var def = EconomyCatalog.GetCrop(cropId);
            if (def.UnlockStar > State.StarLevel)
            {
                Say($"{def.NameTr} Yıldız {def.UnlockStar} ile açılır", $"{def.NameEn} unlocks at Star {def.UnlockStar}");
                return false;
            }
            if (State.Coins < def.SeedCostCoins)
            {
                Say($"{def.SeedCostCoins} altın gerekli", $"Need {def.SeedCostCoins} coins");
                return false;
            }

            State.Coins -= def.SeedCostCoins;
            float speed = Mathf.Max(0.55f, 1f - (State.WateringLevel - 1) * 0.12f);
            plot.IsPlanted = true;
            plot.Crop = cropId;
            plot.PlantedAtUnixMs = NowMs;
            plot.DurationMs = (long)(def.DurationSeconds * 1000L * speed);
            plot.Watered = false;

            Sfx.Play(Sound.Plant);
            Say($"{def.NameTr} ekildi!", $"Planted {def.NameEn}!");
            SaveAndNotify();
            return true;
        }

        public bool WaterPlot(int plotIndex)
        {
            if (plotIndex < 0 || plotIndex >= State.FarmPlots.Count) return false;
            var plot = State.FarmPlots[plotIndex];
            if (!plot.IsPlanted || plot.Watered || plot.IsReady(NowMs)) return false;

            plot.DurationMs = Math.Max(1000L, plot.DurationMs - (long)(plot.RemainingMs(NowMs) * 0.25));
            plot.Watered = true;
            Sfx.Play(Sound.Water);
            Say("Sulandı! Büyüme %25 hızlandı", "Watered! 25% faster growth");
            SaveAndNotify();
            return true;
        }

        /// <summary>Ripens a growing plot at once, paid with one gem or earned with a rewarded ad.</summary>
        public bool FinishPlot(int plotIndex, bool payWithGem)
        {
            if (plotIndex < 0 || plotIndex >= State.FarmPlots.Count) return false;
            var plot = State.FarmPlots[plotIndex];
            if (!plot.IsPlanted || plot.IsReady(NowMs)) return false;
            if (payWithGem)
            {
                if (State.Gems < 1)
                {
                    Say("Yeterli elmas yok", "Not enough gems");
                    return false;
                }
                State.Gems -= 1;
            }
            plot.PlantedAtUnixMs = NowMs - plot.DurationMs;
            Sfx.Play(Sound.Level);
            Say("Ürün hasada hazır!", "Ready to harvest!");
            SaveAndNotify();
            return true;
        }

        public bool HarvestPlot(int plotIndex)
        {
            if (plotIndex < 0 || plotIndex >= State.FarmPlots.Count) return false;
            var plot = State.FarmPlots[plotIndex];
            if (!plot.IsReady(NowMs)) return false;

            var def = EconomyCatalog.GetCrop(plot.Crop);
            if (StoredItems + def.YieldPerHarvest > State.StorageCapacity)
            {
                Say($"Depo dolu ({StoredItems}/{State.StorageCapacity}). Pişir ya da depoyu büyüt",
                    $"Storage full ({StoredItems}/{State.StorageCapacity}). Cook or upgrade");
                return false;
            }
            Add(State.Crops, plot.Crop.ToString(), def.YieldPerHarvest);
            plot.IsPlanted = false;
            plot.Watered = false;

            EnsureDailyQuests();
            State.DailyHarvests += 1;
            Sfx.Play(Sound.Harvest);
            AddXp(XpHarvest);
            OnCropHarvested?.Invoke(plotIndex, def.Id);
            Say($"+{def.YieldPerHarvest} {def.NameTr} hasat edildi!", $"Harvested +{def.YieldPerHarvest} {def.NameEn}!");
            AdvanceTutorial(0);
            SaveAndNotify();
            return true;
        }

        // ---------- kitchen ----------

        public bool CookRecipe(RecipeId recipeId)
        {
            var def = EconomyCatalog.GetRecipe(recipeId);
            if (!EconomyCatalog.IsRecipeAvailable(recipeId, State.StarLevel)) return false;

            foreach (var kv in def.CropIngredients)
                if (GetCropCount(kv.Key) < kv.Value) return false;
            foreach (var kv in def.RecipeIngredients)
                if (GetRecipeCount(kv.Key) < kv.Value) return false;

            foreach (var kv in def.CropIngredients) Add(State.Crops, kv.Key.ToString(), -kv.Value);
            foreach (var kv in def.RecipeIngredients) Add(State.Recipes, kv.Key.ToString(), -kv.Value);
            Add(State.Recipes, recipeId.ToString(), 1);

            EnsureDailyQuests();
            State.DailyCooks += 1;
            Sfx.Play(Sound.Cook);
            AddXp(XpCook);
            Say($"{def.NameTr} pişirildi!", $"Cooked {def.NameEn}!");
            AdvanceTutorial(1);
            SaveAndNotify();
            return true;
        }

        // ---------- menu and season ----------

        public static bool IsSeasonal(RecipeId id, long nowMs)
        {
            var recipes = EconomyCatalog.Recipes;
            int week = (int)(nowMs / (7L * 24 * 60 * 60 * 1000) % recipes.Count);
            return recipes[week].Id == id || recipes[(week + 3) % recipes.Count].Id == id;
        }

        public bool OnMenu(RecipeId id) => State.ActiveMenu.Contains(id.ToString());

        public void ToggleMenu(RecipeId id)
        {
            string key = id.ToString();
            if (State.ActiveMenu.Contains(key))
            {
                if (State.ActiveMenu.Count <= 1)
                {
                    Say("Menüde en az 1 tarif olmalı", "Keep at least 1 dish on the menu");
                    return;
                }
                State.ActiveMenu.Remove(key);
            }
            else
            {
                if (State.ActiveMenu.Count >= State.MenuSlots)
                {
                    Say($"Menü dolu ({State.MenuSlots} yer)", $"Menu full ({State.MenuSlots} slots)");
                    return;
                }
                State.ActiveMenu.Add(key);
            }
            Sfx.Play(Sound.Tap);
            SaveAndNotify();
        }

        // ---------- cafe ----------

        public int TipFor(float waitedSeconds, int replyBonus)
        {
            // Waiting never drives a customer away, it only lowers the tip.
            float patience = Mathf.Clamp(1f - waitedSeconds / 60f / 15f * 0.4f, 0.4f, 1f);
            float tip = (State.Reputation / 20f + State.DecorScore * 0.5f) * patience;
            return Mathf.Max(1, (int)tip + replyBonus);
        }

        public bool ServeCustomer(CharacterId charId, RecipeId recipeId, int replyBonus, float waitedSeconds)
        {
            var def = EconomyCatalog.GetRecipe(recipeId);
            if (GetRecipeCount(recipeId) < 1)
            {
                Say($"Önce {def.NameTr} pişir!", $"Cook {def.NameEn} first!");
                return false;
            }
            Add(State.Recipes, recipeId.ToString(), -1);

            float price = def.SellCoins;
            if (IsSeasonal(recipeId, NowMs)) price *= EconomyCatalog.SeasonalBonusMultiplier;
            if (OnMenu(recipeId)) price *= 1.10f;
            int tip = TipFor(waitedSeconds, replyBonus);
            bool favorite = CharacterCatalog.Get(charId).FavoriteRecipes.Contains(recipeId);
            if (favorite) tip = Mathf.Max(tip + 1, Mathf.RoundToInt(tip * 1.5f));
            bool goldenHour = World.CozyAtmosphere.IsGoldenHour;
            if (goldenHour) tip = Mathf.Max(tip + 1, Mathf.RoundToInt(tip * 1.25f));
            int total = (int)price + tip;

            State.Coins += total;
            State.TotalOrdersServed += 1;
            EnsureDailyQuests();
            State.DailyServes += 1;

            int satisfaction = Mathf.Clamp(72 + (replyBonus > 0 ? 12 : 0) + (favorite ? 6 : 0) + State.DecorScore * 2 - (int)(waitedSeconds / 60f) * 2, 40, 100);
            State.RecentSatisfaction.Add(satisfaction);
            while (State.RecentSatisfaction.Count > 20) State.RecentSatisfaction.RemoveAt(0);
            int sum = 0;
            foreach (int value in State.RecentSatisfaction) sum += value;
            State.Reputation = sum / State.RecentSatisfaction.Count;

            var mem = GetOrCreateMemory(charId);
            int oldLevel = mem.RelationshipLevel;
            mem.Visits += 1;
            mem.RelationshipLevel = 1 + mem.Visits / 3;
            mem.LastOrders.Add(recipeId.ToString());
            if (mem.LastOrders.Count > 3) mem.LastOrders.RemoveAt(0);
            mem.OneLineMemory = Text($"{mem.Visits}. ziyaretinde {def.NameTr} çok beğendi.", $"Loved the {def.NameEn} on visit #{mem.Visits}.");

            bool leveledBond = mem.RelationshipLevel > oldLevel;
            CropDef giftCrop = null;
            if (leveledBond)
            {
                State.Gems += 1;
                var unlocked = EconomyCatalog.Crops.FindAll(c => c.UnlockStar <= State.StarLevel);
                if (unlocked.Count > 0)
                {
                    giftCrop = unlocked[(mem.Visits + (int)charId) % unlocked.Count];
                    Add(State.Crops, giftCrop.Id.ToString(), 2);
                }
            }

            Sfx.Play(Sound.Coin);
            AddXp(XpServe);
            OnCustomerServed?.Invoke(charId, total, tip);
            if (leveledBond)
            {
                var person = CharacterCatalog.Get(charId);
                string giftTr = giftCrop != null ? $", +2 {giftCrop.NameTr}" : "";
                string giftEn = giftCrop != null ? $", +2 {giftCrop.NameEn}" : "";
                Say($"{person.NameTr} ile yakınlık {mem.RelationshipLevel}! Hediye: +1 Elmas{giftTr}",
                    $"Bond {mem.RelationshipLevel} with {person.NameEn}! Gift: +1 Gem{giftEn}");
            }
            else
            {
                Say(favorite ? $"+{total} altın (+{tip} bahşiş, Favori!)" : $"+{total} altın (+{tip} bahşiş)!",
                    favorite ? $"+{total} coins (+{tip} tip, Favorite!)" : $"+{total} coins (+{tip} tip)!");
            }
            AdvanceTutorial(2);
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
            var recipe = EconomyCatalog.GetRecipe(orderRecipe);
            string name = Text(recipe.NameTr, recipe.NameEn);

            if (mem.Visits > 0 && mem.LastOrders.Count > 0 &&
                Enum.TryParse(mem.LastOrders[mem.LastOrders.Count - 1], out RecipeId lastId))
            {
                var last = EconomyCatalog.GetRecipe(lastId);
                // Alternate between remembering the last visit and the character's own lines.
                if (mem.Visits % 2 == 1)
                {
                    return Text($"Geçen seferki {last.NameTr} harikaydı! Bugün bir {name} alayım.",
                        $"That {last.NameEn} last time was great! Could I get a {name} today?");
                }
            }

            var templates = State.IsTurkish ? card.TemplatesTr : card.TemplatesEn;
            return templates[mem.Visits % templates.Length].Replace("{recipe}", name);
        }

        // ---------- upgrades ----------

        public bool Purchase(UpgradeId id)
        {
            var def = Upgrades.All(State).Find(u => u.Id == id);
            if (def == null || def.Maxed) return false;
            if (State.StarLevel < def.MinStar)
            {
                Say($"Yıldız {def.MinStar} gerekli", $"Requires Star {def.MinStar}");
                return false;
            }
            if (State.Coins < def.Cost)
            {
                Say($"{def.Cost} altın gerekli", $"Need {def.Cost} coins");
                return false;
            }
            State.Coins -= def.Cost;
            switch (id)
            {
                case UpgradeId.FarmPlot: State.FarmPlots.Add(new FarmPlotData { Index = State.FarmPlots.Count }); break;
                case UpgradeId.WateringCan: State.WateringLevel += 1; break;
                case UpgradeId.StorageExpansion: State.StorageCapacity += Upgrades.StorageStep; break;
                case UpgradeId.CafeTable: State.CafeTables += 1; break;
                default:
                    State.UnlockedDecor.Add(id.ToString());
                    State.DecorScore += Upgrades.DecorPoints(id);
                    break;
            }
            Sfx.Play(Sound.Level);
            Say($"{def.NameTr} alındı!", $"Bought {def.NameEn}!");
            AdvanceTutorial(3);
            SaveAndNotify();
            return true;
        }

        // ---------- gems ----------

        public int AdGemsLeft
        {
            get
            {
                long today = Today;
                return State.LastGemDay == today
                    ? Mathf.Max(0, EconomyCatalog.MaxDailyFreeGems - State.AdGemsToday)
                    : EconomyCatalog.MaxDailyFreeGems;
            }
        }

        public bool ClaimAdGem()
        {
            if (AdGemsLeft <= 0) return false;
            long today = Today;
            if (State.LastGemDay != today)
            {
                State.LastGemDay = today;
                State.AdGemsToday = 0;
            }
            State.AdGemsToday += 1;
            State.Gems += 1;
            Sfx.Play(Sound.Coin);
            Say($"+1 Elmas! Bugün kalan: {AdGemsLeft}", $"+1 Gem! Left today: {AdGemsLeft}");
            SaveAndNotify();
            return true;
        }

        public struct DailyQuestInfo
        {
            public int Index;
            public string TitleTr, TitleEn;
            public int Progress, Target;
            public int RewardCoins, RewardGems;
            public bool Claimed;
            public bool Ready => !Claimed && Progress >= Target;
        }

        private void EnsureDailyQuests()
        {
            long today = Today;
            if (State.DailyQuestDay == today) return;
            State.DailyQuestDay = today;
            State.DailyHarvests = 0;
            State.DailyCooks = 0;
            State.DailyServes = 0;
            State.DailyClaimedMask = 0;
        }

        public List<DailyQuestInfo> GetDailyQuests()
        {
            EnsureDailyQuests();
            return new List<DailyQuestInfo>
            {
                new DailyQuestInfo
                {
                    Index = 0, TitleTr = "Tarladan hasat et", TitleEn = "Harvest crops",
                    Progress = State.DailyHarvests, Target = 6, RewardCoins = 45, RewardGems = 1,
                    Claimed = (State.DailyClaimedMask & 1) != 0
                },
                new DailyQuestInfo
                {
                    Index = 1, TitleTr = "Mutfakta pişir", TitleEn = "Cook dishes",
                    Progress = State.DailyCooks, Target = 4, RewardCoins = 55, RewardGems = 1,
                    Claimed = (State.DailyClaimedMask & 2) != 0
                },
                new DailyQuestInfo
                {
                    Index = 2, TitleTr = "Müşteri servis et", TitleEn = "Serve customers",
                    Progress = State.DailyServes, Target = 5, RewardCoins = 75, RewardGems = 2,
                    Claimed = (State.DailyClaimedMask & 4) != 0
                }
            };
        }

        public bool HasClaimableDailyQuest
        {
            get
            {
                foreach (var q in GetDailyQuests())
                    if (q.Ready) return true;
                return false;
            }
        }

        public bool ClaimDailyQuest(int index)
        {
            var quests = GetDailyQuests();
            if (index < 0 || index >= quests.Count) return false;
            var q = quests[index];
            if (!q.Ready) return false;
            State.DailyClaimedMask |= 1 << index;
            State.Coins += q.RewardCoins;
            State.Gems += q.RewardGems;
            Sfx.Play(Sound.Level);
            Say($"+{q.RewardCoins} altın, +{q.RewardGems} elmas!", $"+{q.RewardCoins} coins, +{q.RewardGems} gems!");
            SaveAndNotify();
            return true;
        }

        // ---------- offline income ----------

        private void CollectOffline(long since)
        {
            if (since <= 0) return;
            // Unclaimed income counts toward the same cap, so reopening cannot stack past it.
            var pending = State.Offline;
            int minutes = (int)Math.Min((NowMs - since) / 60000L, EconomyCatalog.MaxOfflineHours * 60 - pending.Minutes);
            if (minutes < MinOfflineMinutes || State.TotalOrdersServed == 0) return;

            int customers = Mathf.Max(1, minutes / OfflineMinutesPerCustomer) * State.CafeTables;
            int each = 12 + State.StarLevel * 4 + State.Reputation / 15 + State.DecorScore;
            var visitors = CharacterCatalog.Characters;
            State.Offline = new OfflineEarnings
            {
                Minutes = pending.Minutes + minutes,
                Customers = pending.Customers + customers,
                Coins = pending.Coins + customers * each,
                Visitor = visitors[(minutes + State.TotalOrdersServed) % visitors.Count].Id
            };
            LocalSaveManager.Save(State);
        }

        public void ClaimOffline(bool doubled)
        {
            if (PendingOffline == null) return;
            State.Coins += State.Offline.Coins * (doubled ? 2 : 1);
            State.Offline = default;
            Sfx.Play(Sound.Coin);
            SaveAndNotify();
        }

        // ---------- tutorial, settings ----------

        private void AdvanceTutorial(int expected)
        {
            if (State.TutorialStep != expected) return;
            State.TutorialStep += 1;
            if (State.TutorialStep < TutorialSteps) return;
            State.Coins += TutorialRewardCoins;
            State.Gems += TutorialRewardGems;
            OnTutorialFinished?.Invoke();
        }

        public void SkipTutorial()
        {
            State.TutorialStep = TutorialSteps;
            SaveAndNotify();
        }

        public void SetLanguage(bool turkish)
        {
            State.IsTurkish = turkish;
            SaveAndNotify();
        }

        public void SetSound(bool on)
        {
            State.SoundOn = on;
            SaveAndNotify();
        }

        /// <summary>Deletes all local save data and starts a fresh game, keeping language and sound preferences.</summary>
        public void ResetProgress()
        {
            bool turkish = State.IsTurkish;
            bool soundOn = State.SoundOn;
            LocalSaveManager.DeleteAll();
            _pausedAt = 0;
            SelectedSeed = CropId.Wheat;
            State = GameState.CreateDefault();
            State.IsTurkish = turkish;
            State.SoundOn = soundOn;
            EnsureDefaults();
            OnProgressReset?.Invoke();
            SaveAndNotify();
            Say("Tüm oyun verileri silindi", "All game data deleted");
        }

        private void AddXp(int amount)
        {
            State.Xp += amount;
            while (State.Xp >= EconomyCatalog.XpThresholdForStar(State.StarLevel + 1))
            {
                State.StarLevel += 1;
                State.MenuSlots = State.StarLevel >= 3 ? 3 : 2;
                Sfx.Play(Sound.Level);
                OnStarLevelUp?.Invoke(State.StarLevel);
            }
        }

        /// <summary>For tools that edit the state directly (preview captures).</summary>
        public void AddRefresh() => SaveAndNotify();

        private void Say(string tr, string en) => OnStatusMessage?.Invoke(Text(tr, en));

        private void SaveAndNotify()
        {
            LocalSaveManager.Save(State);
            OnStateChanged?.Invoke();
        }
    }
}
