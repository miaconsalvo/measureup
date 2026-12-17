using System;
using System.Collections.Generic;
using System.Linq;
using Mystie.Core;
using Mystie.Dressup;
using UnityEngine;

namespace Mystie
{
    public static class SaveDataManager
    {
        public static GameData gameData { get; private set; }

        public static void SaveGameData()
        {
            if (gameData == null)
            {
                Debug.Log("SaveDataManager: No game data to be saved.");
                return;
            }

            SaveManager.SaveGameToFile(gameData);
        }

        public static void LoadGameData(GameData newGameData)
        {
            if (newGameData == null)
            {
                Debug.Log("SaveDataManager: No game data to be loaded.");
                return;
            }

            gameData = newGameData;
            gameData.EnsureInitialized();

            if (!string.IsNullOrEmpty(gameData.playerName))
                GameManager.playerName = gameData.playerName;

            EpisodeManager episodeManager = EpisodeManager.Instance;
            if (episodeManager != null) episodeManager.SetEpisodeIndex(gameData.episodeIndex);
        }

        #region Save Data

        public static void SavePlayerName(string newPlayerName)
        {
            gameData.playerName = newPlayerName;
            GameManager.playerName = newPlayerName;
        }

        public static void SaveEpisodeIndex(int newIndex)
        {
            gameData.episodeIndex = newIndex;
        }

        public static void SaveMoneyAmount(int newMoneyAmount)
        {
            gameData.moneyAmount = newMoneyAmount;
        }

        public static void SaveReaction(string name, Reaction reaction)
        {
            if (string.IsNullOrEmpty(name)) return;

            ReactionEntry entry = gameData.reactions.FirstOrDefault(
                e => string.Equals(e.name, name, StringComparison.OrdinalIgnoreCase));

            if (entry == null)
            {
                entry = new ReactionEntry { name = name };
                gameData.reactions.Add(entry);
            }

            entry.reaction = (int)reaction;
        }

        public static Reaction GetReaction(string name)
        {
            if (gameData == null || string.IsNullOrEmpty(name)) return Reaction.Neutral;

            ReactionEntry entry = gameData.reactions.FirstOrDefault(
                e => string.Equals(e.name, name, StringComparison.OrdinalIgnoreCase));

            return entry != null ? (Reaction)entry.reaction : Reaction.Neutral;
        }

        public static void SaveInventory(List<ItemScriptable> ownedClothing, List<ClothingKitScriptable> ownedKits)
        {
            gameData.inventoryData.ownedClothingIds = ownedClothing.Select(c => c.id).ToList();
            gameData.inventoryData.ownedKitIds = ownedKits.Select(k => k.id).ToList();
        }

        public static void SaveTags(string name, List<ClothingTag> tags)
        {
            if (string.IsNullOrEmpty(name)) return;

            TagEntry entry = gameData.tags.FirstOrDefault(
                e => string.Equals(e.contestantId, name, StringComparison.OrdinalIgnoreCase));

            if (entry == null)
            {
                entry = new TagEntry { contestantId = name };
                gameData.tags.Add(entry);
            }

            entry.tagNames = tags == null
                ? new List<string>()
                : tags.Where(t => t != null).Select(t => t.name).ToList();
        }

        public static bool HasSavedTag(string contestantId, string tag)
        {
            if (gameData == null || string.IsNullOrEmpty(contestantId)) return false;

            TagEntry entry = gameData.tags.FirstOrDefault(
                e => string.Equals(e.contestantId, contestantId, StringComparison.OrdinalIgnoreCase));

            return entry != null && entry.tagNames.Contains(tag);
        }

        public static List<Email> GetEmails()
        {
            return gameData.emails;
        }

        public static void SaveEmails(List<Email> emails)
        {
            gameData.emails = emails;
        }

        #endregion
    }
}
