using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace TarlaKafe.Core
{
    [Serializable]
    public class FarmPlotData
    {
        public int Index;
        public bool IsPlanted;
        public CropId Crop;
        public long PlantedAtUnixMs;
        public long DurationMs;
        public bool Watered;

        public float Progress01(long nowMs)
        {
            if (!IsPlanted || DurationMs <= 0) return 0f;
            return Mathf.Clamp01((float)(nowMs - PlantedAtUnixMs) / DurationMs);
        }

        public long RemainingMs(long nowMs)
        {
            if (!IsPlanted) return 0L;
            long rem = (PlantedAtUnixMs + DurationMs) - nowMs;
            return rem > 0 ? rem : 0L;
        }

        public bool IsReady(long nowMs) => IsPlanted && RemainingMs(nowMs) == 0L;
    }

    [Serializable]
    public class CustomerMemoryData
    {
        public CharacterId Character;
        public int Visits;
        public int RelationshipLevel = 1;
        public List<string> LastOrders = new List<string>();
        public string OneLineMemory = "";
    }

    [Serializable]
    public class InventoryEntry
    {
        public string Key;
        public int Count;
    }

    [Serializable]
    public class GameState
    {
        public int SchemaVersion = 1;
        public int Coins = 100;
        public int Gems = 5;
        public int StarLevel = 1;
        public int Xp = 0;
        public int Reputation = 50;
        public int CafeTables = 2;
        public int MenuSlots = 2;
        public int StorageCapacity = 24;
        public int WateringLevel = 1;
        public int DecorScore = 0;
        public int TotalOrdersServed = 0;
        public long LastSavedUnixMs = 0;
        public bool IsTurkish = true;
        public bool SoundOn = true;
        /// <summary>0 harvest, 1 cook, 2 serve, 3 invest, 4 done.</summary>
        public int TutorialStep = 0;
        public long LastGemDay = 0;
        public int AdGemsToday = 0;
        public long DailyQuestDay = 0;
        public int DailyHarvests = 0;
        public int DailyCooks = 0;
        public int DailyServes = 0;
        public int DailyClaimedMask = 0;
        /// <summary>Unclaimed offline income; saved so closing the game cannot lose it.</summary>
        public OfflineEarnings Offline;
        public List<string> ActiveMenu = new List<string>();
        public List<int> RecentSatisfaction = new List<int>();

        public List<FarmPlotData> FarmPlots = new List<FarmPlotData>();
        public List<InventoryEntry> Crops = new List<InventoryEntry>();
        public List<InventoryEntry> Recipes = new List<InventoryEntry>();
        public List<string> UnlockedDecor = new List<string>();
        public List<CustomerMemoryData> Memories = new List<CustomerMemoryData>();

        public static GameState CreateDefault()
        {
            var st = new GameState
            {
                IsTurkish = Application.systemLanguage == SystemLanguage.Turkish
            };
            for (int i = 0; i < 4; i++) st.FarmPlots.Add(new FarmPlotData { Index = i });
            // One ripe plot so the first lesson (harvest) can be done right away.
            st.FarmPlots[0].IsPlanted = true;
            st.FarmPlots[0].Crop = CropId.Wheat;
            st.FarmPlots[0].DurationMs = 1000;
            st.Crops.Add(new InventoryEntry { Key = CropId.Wheat.ToString(), Count = 4 });
            st.Crops.Add(new InventoryEntry { Key = CropId.Tomato.ToString(), Count = 2 });
            st.Recipes.Add(new InventoryEntry { Key = RecipeId.Bread.ToString(), Count = 1 });
            return st;
        }
    }

    /// <summary>
    /// Offline-first JSON save manager with checksum verification.
    /// </summary>
    public static class LocalSaveManager
    {
        [Serializable]
        private class SaveEnvelope
        {
            public uint Checksum;
            public string Payload;
        }

        private static string SavePath => Path.Combine(Application.persistentDataPath, "tarla_kafe_unity_save.json");

        public static void Save(GameState state)
        {
            state.LastSavedUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string payload = JsonUtility.ToJson(state);
            var env = new SaveEnvelope { Checksum = ComputeCrc32(payload), Payload = payload };
            // Write beside the save and swap, so being killed mid-write cannot destroy progress.
            string temp = SavePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(env), Encoding.UTF8);
            if (File.Exists(SavePath)) File.Replace(temp, SavePath, SavePath + ".bak");
            else File.Move(temp, SavePath);
        }

        public static GameState Load() => TryRead(SavePath) ?? TryRead(SavePath + ".bak") ?? GameState.CreateDefault();

        public static void DeleteAll()
        {
            DeleteIfExists(SavePath);
            DeleteIfExists(SavePath + ".bak");
            DeleteIfExists(SavePath + ".tmp");
        }

        private static void DeleteIfExists(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save at {path} could not be deleted: {e.Message}");
            }
        }

        private static GameState TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var env = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path, Encoding.UTF8));
                if (env == null || string.IsNullOrEmpty(env.Payload)) return null;
                if (ComputeCrc32(env.Payload) != env.Checksum) return null;
                return JsonUtility.FromJson<GameState>(env.Payload);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save at {path} could not be read: {e.Message}");
                return null;
            }
        }

        private static uint ComputeCrc32(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in bytes)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++)
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : (crc >> 1);
            }
            return ~crc;
        }
    }
}
