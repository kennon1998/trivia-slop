using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TriviaSlop
{
    [Serializable]
    public class Question
    {
        public string id;
        public string category;
        public string difficulty; // easy | medium | hard
        public string type;       // multiple | boolean
        public string prompt;
        public string correct;
        public string[] distractors;
    }

    [Serializable]
    public class PackMeta
    {
        public string id;
        public string name;
        public string source;
        public string license;
        public string licenseUrl;
    }

    [Serializable]
    class PackFile
    {
        public PackMeta pack;
        public Question[] questions;
    }

    /// <summary>
    /// Loads every pack in StreamingAssets/Questions/*.json. Packs stay as separate, readable files
    /// so each keeps its own license (e.g. Open Trivia DB is CC BY-SA 4.0 and must stay unmodified
    /// and attributed). Only the host needs the bank; clients receive questions over the network.
    /// </summary>
    public static class QuestionBank
    {
        public static readonly List<Question> All = new();
        public static readonly List<PackMeta> Packs = new();

        /// <summary>Lobby category groups, in display order.</summary>
        public static readonly string[] Groups =
        {
            "General", "Entertainment", "Science & Nature", "Geography", "History", "Sports", "Arts & Culture",
        };

        public static bool Loaded { get; private set; }

        public static void Load()
        {
            All.Clear();
            Packs.Clear();
            string dir = Path.Combine(Application.streamingAssetsPath, "Questions");
            if (!Directory.Exists(dir))
            {
                Debug.LogWarning($"[QuestionBank] No question folder at {dir}");
                Loaded = true;
                return;
            }
            foreach (var file in Directory.GetFiles(dir, "*.json"))
            {
                try
                {
                    var pack = JsonUtility.FromJson<PackFile>(File.ReadAllText(file));
                    if (pack?.questions == null) continue;
                    int added = 0;
                    foreach (var q in pack.questions)
                    {
                        if (string.IsNullOrWhiteSpace(q.prompt) || string.IsNullOrWhiteSpace(q.correct) ||
                            q.distractors == null || q.distractors.Length == 0) continue;
                        All.Add(q);
                        added++;
                    }
                    if (pack.pack != null) Packs.Add(pack.pack);
                    Debug.Log($"[QuestionBank] {Path.GetFileName(file)}: {added} questions");
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[QuestionBank] Skipping {file}: {e.Message}");
                }
            }
            Loaded = true;
            Debug.Log($"[QuestionBank] {All.Count} questions loaded from {Packs.Count} pack(s)");
        }

        /// <summary>Maps a raw source category (e.g. "Entertainment: Video Games") to a lobby group.</summary>
        public static string GroupOf(string category)
        {
            if (string.IsNullOrEmpty(category)) return "General";
            if (category.StartsWith("Entertainment")) return "Entertainment";
            if (category.StartsWith("Science") || category == "Animals") return "Science & Nature";
            switch (category)
            {
                case "Geography": return "Geography";
                case "History":
                case "Politics": return "History";
                case "Sports":
                case "Vehicles": return "Sports";
                case "Art":
                case "Mythology":
                case "Celebrities": return "Arts & Culture";
                default: return "General";
            }
        }

        /// <summary>Short label for the category pill: "Entertainment: Video Games" → "Video Games".</summary>
        public static string ShortName(string category)
        {
            if (string.IsNullOrEmpty(category)) return "Trivia";
            int i = category.IndexOf(':');
            return i >= 0 ? category.Substring(i + 1).Trim() : category;
        }

        public static int CountInGroups(IList<string> groups)
        {
            if (groups == null || groups.Count == 0) return All.Count;
            return All.Count(q => groups.Contains(GroupOf(q.category)));
        }

        public static string Attribution()
        {
            var parts = Packs.Where(p => !string.IsNullOrEmpty(p.license))
                .Select(p => $"{p.name} ({p.source?.Replace("https://", "")}) · {p.license}");
            return string.Join("   ", parts);
        }
    }
}

