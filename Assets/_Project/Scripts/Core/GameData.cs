using System.Collections.Generic;
using UnityEngine;

namespace Mystie
{
    [System.Serializable]
    public class ReactionEntry
    {
        public string name;
        public int reaction; // Reaction enum value (-1, 0, 1)
    }

    [System.Serializable]
    public class TagEntry
    {
        public string contestantId;
        public List<string> tagNames = new List<string>();
    }

    [System.Serializable]
    public class InventoryData
    {
        public List<string> ownedClothingIds = new List<string>();
        public List<string> ownedKitIds = new List<string>();
    }

    [System.Serializable]
    public class GameData
    {
        private const string BASE_SAVE_DATA_PATH = "Save Data";
        public static string DEFAULT_PLAYER_NAME = "Cindy";

        public string playerName;
        public int moneyAmount;
        public int episodeIndex;
        public string versionNumber;
        public InventoryData inventoryData;
        public List<ReactionEntry> reactions = new List<ReactionEntry>();
        public List<TagEntry> tags = new List<TagEntry>();
        public List<Email> emails = new List<Email>();

        /// <summary>
        /// Plain constructor - no asset loading, so JsonUtility can build one while reading a save.
        /// Use NewGameData() to start a fresh game.
        /// </summary>
        public GameData()
        {
            playerName = DEFAULT_PLAYER_NAME;
            moneyAmount = 0;
            episodeIndex = 0;
            versionNumber = Application.version;
            inventoryData = new InventoryData();
        }

        public static GameData NewGameData()
        {
            GameData gameData = new GameData();

            SaveDataScriptable s = Resources.Load<SaveDataScriptable>(BASE_SAVE_DATA_PATH);
            if (s == null)
            {
                Debug.LogError("SaveManager: Save Data not found.");
                return gameData;
            }

            gameData.playerName = s.playerName;
            gameData.moneyAmount = s.startingMoney;
            return gameData;
        }

        /// <summary>Makes sure nothing is null after JsonUtility loads an older/partial save.</summary>
        public void EnsureInitialized()
        {
            if (inventoryData == null) inventoryData = new InventoryData();
            if (inventoryData.ownedClothingIds == null) inventoryData.ownedClothingIds = new List<string>();
            if (inventoryData.ownedKitIds == null) inventoryData.ownedKitIds = new List<string>();
            if (reactions == null) reactions = new List<ReactionEntry>();
            if (tags == null) tags = new List<TagEntry>();
            if (emails == null) emails = new List<Email>();
        }
    }
}
