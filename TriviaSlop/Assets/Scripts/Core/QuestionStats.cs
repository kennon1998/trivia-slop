using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Real difficulty from play: the host counts how many players got each question right and,
    /// once a question has enough answers, rates it from that instead of the pack's label.
    /// Kept in its own file so the licensed packs stay unmodified.
    /// shortcut: stats live only on each host's machine; upgrade to a shared backend if the game gets one.
    /// </summary>
    public static class QuestionStats
    {
        public const int MinAnswers = 8;

        [Serializable]
        class SaveFile { public List<string> ids = new(); public List<int> asked = new(); public List<int> right = new(); }

        static Dictionary<string, (int asked, int right)> _stats;
        static string FilePath => Path.Combine(Application.persistentDataPath, "question-stats.json");

        static Dictionary<string, (int asked, int right)> Stats
        {
            get
            {
                if (_stats != null) return _stats;
                _stats = new Dictionary<string, (int, int)>();
                try
                {
                    if (File.Exists(FilePath))
                    {
                        var f = JsonUtility.FromJson<SaveFile>(File.ReadAllText(FilePath));
                        for (int i = 0; i < f.ids.Count && i < f.asked.Count && i < f.right.Count; i++)
                            _stats[f.ids[i]] = (f.asked[i], f.right[i]);
                    }
                }
                catch (Exception e) { Debug.LogWarning($"[QuestionStats] Ignoring unreadable stats: {e.Message}"); }
                return _stats;
            }
        }

        public static void Record(string id, int asked, int right)
        {
            if (string.IsNullOrEmpty(id) || asked <= 0) return;
            Stats.TryGetValue(id, out var s);
            Stats[id] = (s.asked + asked, s.right + right);
        }

        public static void Save()
        {
            if (_stats == null) return;
            var f = new SaveFile();
            foreach (var kv in _stats) { f.ids.Add(kv.Key); f.asked.Add(kv.Value.asked); f.right.Add(kv.Value.right); }
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(f));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogWarning($"[QuestionStats] Could not save: {e.Message}"); }
        }

        /// <summary>The difficulty to show and score with: measured if we have enough answers, else the pack's label.</summary>
        public static string DifficultyOf(Question q)
        {
            Stats.TryGetValue(q.id ?? "", out var s);
            return Rate(q.type == "boolean", q.difficulty, s.asked, s.right);
        }

        public static string Rate(bool isBool, string label, int asked, int right)
        {
            if (asked >= MinAnswers)
            {
                // subtract lucky guesses: random clicking gets 50% on true/false and 25% on four choices
                float chance = isBool ? 0.5f : 0.25f;
                float skill = ((float)right / asked - chance) / (1f - chance);
                return skill >= 0.65f ? "easy" : skill >= 0.3f ? "medium" : "hard";
            }
            if (string.IsNullOrEmpty(label)) label = "medium";
            // a coin-flip question is never worth the full hard bonus
            return isBool && label == "hard" ? "medium" : label;
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void SelfCheck()
        {
            Debug.Assert(Rate(false, "hard", 3, 3) == "hard", "too few answers keeps the label");
            Debug.Assert(Rate(true, "hard", 0, 0) == "medium", "true/false hard caps at medium");
            Debug.Assert(Rate(false, "hard", 10, 9) == "easy", "90% right on four choices is easy");
            Debug.Assert(Rate(false, "easy", 10, 3) == "hard", "30% right on four choices is near guessing");
            Debug.Assert(Rate(true, "easy", 10, 6) == "hard", "60% on true/false is near guessing");
        }
#endif
    }
}
