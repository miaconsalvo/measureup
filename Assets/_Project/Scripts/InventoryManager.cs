using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mystie.Core;
using UnityEngine;

namespace Mystie.Dressup
{
    public class InventoryManager : MonoBehaviour
    {
        public event Action<int> onMoneyUpdated;
        public static Dictionary<string, ItemScriptable> clothingLookup;
        public static Dictionary<string, ClothingKitScriptable> kitLookup;

        [field: SerializeField] public int moneyAmount { get; private set; }
        [field: SerializeField] public List<ItemScriptable> ownedClothing { get; private set; }
        [field: SerializeField] public List<ClothingKitScriptable> ownedKits { get; private set; }

        public static void LoadClothingData()
        {
            // Load all ScriptableObjects from Resources folder
            clothingLookup = BuildLookup(Resources.LoadAll<ItemScriptable>("Clothing"), c => c.id, "clothing item");
            kitLookup = BuildLookup(Resources.LoadAll<ClothingKitScriptable>("Clothing Kits"), k => k.id, "clothing kit");
            Debug.Log($"[LoadClothingData] kitLookup count: {(kitLookup == null ? "NULL" : kitLookup.Count.ToString())}");
        }

        // Missing or duplicate id logs which asset is at fault.
        private static Dictionary<string, T> BuildLookup<T>(T[] assets, Func<T, string> getId, string label)
            where T : UnityEngine.Object
        {
            Dictionary<string, T> lookup = new Dictionary<string, T>();
            foreach (T asset in assets)
            {
                string id = getId(asset);
                if (string.IsNullOrEmpty(id))
                {
                    Debug.LogError($"[Inventory] {label} '{asset.name}' has no id and cannot be saved or loaded.", asset);
                    continue;
                }
                if (lookup.ContainsKey(id))
                {
                    Debug.LogError($"[Inventory] Duplicate {label} id '{id}' on '{asset.name}' (already used by '{lookup[id].name}').", asset);
                    continue;
                }
                lookup.Add(id, asset);
            }
            return lookup;
        }

        public void Initialize(EpisodeScriptable episode)
        {
            LoadInventory(SaveDataManager.gameData);
            AddClothes(episode.startingClothes);
        }

        public void AddClothes(List<ItemScriptable> newClothes)
        {
            if (newClothes == null) return;
            foreach (ItemScriptable clothing in newClothes)
            {
                // No duplicates (earlier episodes' starting clothes are already in the saved inventory)
                if (clothing != null && !ownedClothing.Contains(clothing)) ownedClothing.Add(clothing);
            }
        }

        public void AddClothingKit(ClothingKitScriptable newClothingKit)
        {
            Debug.Log("Added kit " + newClothingKit.ToString());
            //foreach (ItemScriptable garment in newClothingKit.garments)
            //Debug.Log(garment.ToString());
            ownedKits.Add(newClothingKit);
            AddClothes(newClothingKit.garments);
        }

        public void GainMoney(int amount)
        {
            moneyAmount += amount;
            moneyAmount = Mathf.Max(moneyAmount, 0);

            onMoneyUpdated?.Invoke(moneyAmount);
            Debug.Log($"{amount}$ {(amount >= 0 ? "gained" : "spent")}. New total is {moneyAmount}$.");
        }

        public void LoadInventory(GameData data)
        {
            if (data == null || data.inventoryData == null) return;

            Debug.Log($"[LoadInventory] Kit IDs in gameData: {string.Join(", ", data.inventoryData.ownedKitIds)}");
            Debug.Log($"[LoadInventory] kitLookup count: {(kitLookup == null ? "NULL" : kitLookup.Count.ToString())}");

            moneyAmount = data.moneyAmount;
            ownedClothing = data.inventoryData.ownedClothingIds
                .Where(id => clothingLookup.ContainsKey(id))
                .Select(id => clothingLookup[id])
                .ToList();

            ownedKits = data.inventoryData.ownedKitIds
                .Where(id => kitLookup.ContainsKey(id))
                .Select(id => kitLookup[id])
                .ToList();

            Debug.Log($"[LoadInventory] Kits resolved: {ownedKits.Count}");
        }

        public void SaveInventory()
        {
            SaveDataManager.SaveMoneyAmount(moneyAmount);
            SaveDataManager.SaveInventory(ownedClothing, ownedKits);
        }
    }
}
