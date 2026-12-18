using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mystie.Core;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using Yarn.Unity;

namespace Mystie.Dressup
{
    public enum Reaction { Neutral = 0, Positive = 1, Negative = -1 }

    public class DressupManager : MonoBehaviour
    {
        public event Action<ItemScriptable> onItemAdded;
        public event Action<ItemScriptable> onItemRemoved;

        public ContestantData contestant { get; private set; }
        public Reaction reaction { get; private set; }
        [field: SerializeField] public ClothingTag trendingTag { get; private set; }
        [field: SerializeField] public Dictionary<ItemType, ItemScriptable> items { get; private set; }

        [SerializeField] private Dictionary<ItemType, ItemScriptable> startingItems;
        [SerializeField] private Dictionary<ItemType, ItemScriptable> underwearItems;

        public List<ClothingTag> currentTags { get; private set; }

        private List<LocalizedString> opinionsAvailable;
        private List<LocalizedString> opinionsUsed;

        private int negativeCount = 0;
        private int positiveCount = 0;

        public void Initialize(ContestantData contestantData)
        {
            items = new Dictionary<ItemType, ItemScriptable>();

            currentTags = new List<ClothingTag>();
            opinionsAvailable = new List<LocalizedString>();
            opinionsUsed = new List<LocalizedString>();

            contestant = contestantData;
            SetModel(contestant);
        }

        public void SetModel(ContestantData newContestant)
        {
            contestant = newContestant;

            if (contestant == null) return;

            startingItems = new Dictionary<ItemType, ItemScriptable>();
            underwearItems = new Dictionary<ItemType, ItemScriptable>();

            foreach (ItemScriptable item in contestant.startingClothes) startingItems.Add(item.type, item);
            foreach (ItemScriptable item in contestant.underwear) underwearItems.Add(item.type, item);

            foreach (ItemScriptable item in startingItems.Values) AddItem(item);
            foreach (ItemType itemType in underwearItems.Keys)
            {
                if (underwearItems.ContainsKey(itemType) && !items.ContainsKey(itemType))
                    AddItem(underwearItems[itemType]);
            }

            LogCurrentOutfit("SetModel: " + (contestant != null ? contestant.name : "null contestant"));
        }

        public string FitCheck()
        {
            var tiers = contestant.opinionConditions
                .Where(MeetsConditions)
                .GroupBy(c => c.priority)
                .OrderByDescending(g => g.Key);

            foreach (var tier in tiers)
            {
                List<LocalizedString> pool = tier
                    .SelectMany(c => c.opinions)
                    .Except(opinionsUsed)
                    .ToList();

                if (pool.Count == 0) break;

                LocalizedString opinion = pool[UnityEngine.Random.Range(0, pool.Count)];
                opinionsUsed.Add(opinion);
                return opinion.GetLocalizedString(new { items = items.Values.ToList() });
            }

            return contestant.opinionDefault.GetLocalizedString();
        }

        public bool IsFitAppropriate()
        {
            foreach (ItemType type in items.Keys)
            {
                if (underwearItems.TryGetValue(type, out ItemScriptable underwear)
                    && items[type] == underwear) return false;
            }

            return true;
        }

        #region Item Management

        public void UpdateTags()
        {
            // Check positive and negative tags count
            negativeCount = 0;
            positiveCount = 0;

            foreach (ClothingTag tag in currentTags.Distinct())
            {
                if (contestant.positiveTags.Contains(tag))
                    positiveCount++;
                if (contestant.negativeTags.Contains(tag))
                    negativeCount++;
            }
        }

        public void AddItem(ItemScriptable item)
        {
            if (item == null || items.ContainsValue(item))
                return;

            if (items.ContainsKey(item.type)
                && items[item.type] != null
                && items[item.type] != item)
            {
                RemoveItem(items[item.type], true);
            }
            //else items.Add(item.type, item);
            items[item.type] = item;

            List<ClothingTag> effectiveTags = LevelManager.Instance?.GetEffectiveTags(item) ?? item.tags;
            foreach (ClothingTag tag in effectiveTags)
                currentTags.Add(tag);

            onItemAdded?.Invoke(item);

            UpdateTags();

            Debug.Log("Added " + item.name + "(" + item.type + ")");
        }

        public void RemoveItem(ItemScriptable item, bool swapping = false)
        {
            if (item == null || !items.ContainsValue(item)) return;

            List<ClothingTag> effectiveTags = LevelManager.Instance?.GetEffectiveTags(item) ?? item.tags;
            foreach (ClothingTag tag in effectiveTags)
                if (currentTags.Contains(tag)) currentTags.Remove(tag);

            items[item.type] = null;

            onItemRemoved?.Invoke(item);

            if (!swapping && !contestant.underwear.Contains(item) && underwearItems.ContainsKey(item.type))
                AddItem(underwearItems[item.type]);

            UpdateTags();

            Debug.Log("Removed " + item.name + "(" + item.type + ")");
        }

        public void LogCurrentOutfit(string context = "")
        {
            string label = string.IsNullOrEmpty(context) ? "Current outfit" : $"Outfit [{context}]";

            if (items == null || items.Count == 0)
            {
                Debug.Log($"{label}: items dict is empty or null.");
                return;
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine(label + ":");

            foreach (var kvp in items)
            {
                string itemName = kvp.Value != null ? $"{kvp.Value.name} (tags: {string.Join(", ", kvp.Value.tags)})" : "null";
                sb.AppendLine($"  [{kvp.Key}] → {itemName}");
            }

            Debug.Log(sb.ToString());
        }

        #endregion

        #region Level Flow

        private bool MeetsConditions(OpinionCondition condition)
        {
            // Required tags: AND by default, OR if requireAny is set
            if (condition.requiredTags.Count > 0)
            {
                bool requiredMet = condition.requireAny
                    ? condition.requiredTags.Any(tag => currentTags.Contains(tag))
                    : condition.requiredTags.All(tag => currentTags.Contains(tag));

                if (!requiredMet) return false;
            }

            // Excluded tags: ANY present disqualifies the condition
            foreach (ClothingTag tag in condition.excludedTags)
            {
                if (currentTags.Contains(tag)) return false;
            }

            if (negativeCount < condition.minNegativeTags
                || positiveCount < condition.minPositiveTags)
            {
                return false;
            }

            return true;
        }

        public bool CheckStyleRule()
        {
            return LevelManager.Instance.episode.styleRule.Check(this);
        }

        public bool CheckTrending()
        {
            //return LevelManager.Instance.episode.trendingRule.Check(currentTags);
            foreach (ItemScriptable item in items.Values)
                if (item != null && LevelManager.Instance.GetEffectiveTags(item)
                    .Contains(trendingTag))
                    return true;
            return false;
        }

        #endregion

        #region Yarn Tags

        // TODO Implement this better
        [YarnFunction("has_tag_current")]
        public static bool HasTag(string tag)
        {
            return HasTag(tag, LevelManager.Instance.dressup.currentTags);
        }

        [YarnFunction("has_tag")]
        public static bool HasTag(string tag, string name)
        {
            return SaveDataManager.HasSavedTag(name, tag);
        }

        public static bool HasTag(string tag, List<ClothingTag> tags)
        {
            if (tags.IsNullOrEmpty()) return false;

            return tags.Any(t => t.name == tag);
        }

        [YarnFunction("neg_tags")]
        public static int GetNegativeTags()
        {
            return LevelManager.Instance.dressup.negativeCount;
        }

        [YarnFunction("pos_tags")]
        public static int GetPositiveTag()
        {
            return LevelManager.Instance.dressup.positiveCount;
        }

        [YarnFunction("get_item")]
        public static string GetItemWithTag(string s)
        {
            if (!HasTag(s)) return null;

            foreach (ItemScriptable item in LevelManager.Instance.dressup.items.Values)
            {
                if (item == null) continue;
                // Effective tags, so tags granted by episode rules count too.
                if (LevelManager.Instance.GetEffectiveTags(item).Any(t => t != null && t.name == s))
                    return item.displayName.GetLocalizedString().ToLower();
            }

            return null;
        }

        [YarnCommand("set_reaction")]
        public static void SetReaction(string name, int reaction)
        {
            if (LevelManager.Instance != null) LevelManager.Instance.dressup.reaction = (Reaction)reaction;
            SaveDataManager.SaveReaction(name, (Reaction)reaction);
            Debug.Log($"Reaction set for {name} to {(Reaction)reaction}.");
        }

        [YarnFunction("get_reaction")]
        public static int GetReaction(string name)
        {
            return (int)SaveDataManager.GetReaction(name);
        }

        #endregion

        public void SaveTags(string name)
        {
            SaveDataManager.SaveTags(name, currentTags);
        }

        public void RefreshEpisodeTags()
        {
            currentTags.Clear();
            foreach (KeyValuePair<ItemType, ItemScriptable> kvp in items)
            {
                if (kvp.Value == null) continue;
                List<ClothingTag> effectiveTags = LevelManager.Instance?.GetEffectiveTags(kvp.Value) ?? kvp.Value.tags;
                foreach (ClothingTag tag in effectiveTags) currentTags.Add(tag);
            }
            UpdateTags();
        }
    }
}
