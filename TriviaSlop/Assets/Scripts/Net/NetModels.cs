using System;
using System.Collections.Generic;
using System.Linq;

namespace TriviaSlop
{
    public enum Phase { Lobby, Intro, Question, Reveal, Scores, Podium, Brawl }

    /// <summary>One hit in the post-question brawl: attacker (got it right) bonks victim (didn't).</summary>
    [Serializable]
    public class BrawlHit
    {
        public ulong a;
        public ulong v;
    }

    [Serializable]
    public class PlayerInfo
    {
        public ulong id;
        public string name;
        public int color;
        public int face;
        public int score;
        public int prevScore;  // score before the latest reveal (for scoreboard animation)
        public int streak;       // correct answers in a row (on fire at Avatar.FireAt)
        public int missStreak;   // misses in a row (crying at Avatar.CryAt)
        public int bestStreak;   // longest correct run this game
        public int worstMiss;    // longest miss run this game
        public int lostStreak;   // streak that was just snapped by a miss (0 if none)
        public bool connected = true;
        public bool isHost;
        public bool answered;
        public int choice = -1; // only filled in once the answer is revealed
        public bool correct;
        public int gained;
        public bool underdog;   // was in last place this question, so a correct answer scored 1.5x
    }

    /// <summary>The whole game state, broadcast by the host on every change.</summary>
    [Serializable]
    public class NetState
    {
        public int seq;
        public Phase phase;
        public int round;
        public int rounds = 10;
        public float remaining;   // seconds left in this phase when sent
        public float duration;    // full length of this phase
        public List<string> groups = new(); // category filter, empty = all
        public List<PlayerInfo> players = new();

        // current question (empty in lobby)
        public string category;
        public string difficulty;
        public bool doublePoints;  // the final round and one surprise bonus round score double
        public string prompt;
        public string[] choices = new string[0];
        public bool brawls = true;                   // host setting: play the brawl after each reveal
        public List<BrawlHit> brawl = new();         // who bonks whom this round
        public int correctIndex = -1; // -1 until reveal

        public PlayerInfo Find(ulong id) => players.Find(p => p.id == id);
    }

    /// <summary>Client → host command.</summary>
    [Serializable]
    public class Cmd
    {
        public string t;        // hello | answer | rounds | groups | start | again | emote
        public string name;
        public int color;
        public int face;
        public int choice;
        public float elapsed;   // client-measured seconds since the question appeared
        public int rounds;
        public List<string> groups = new();
        public int emote;
        public bool on;
    }

    /// <summary>The local player's chosen look, saved between sessions.</summary>
    [Serializable]
    public class Profile
    {
        public string name = "";
        public int color;
        public int face;

        public static Profile Load()
        {
            var p = new Profile
            {
                name = UnityEngine.PlayerPrefs.GetString("profile.name", ""),
                color = UnityEngine.PlayerPrefs.GetInt("profile.color", UnityEngine.Random.Range(0, 8)),
                face = UnityEngine.PlayerPrefs.GetInt("profile.face", UnityEngine.Random.Range(0, Avatar.FaceCount)),
            };
            if (Career.LockReason(p.face) != null) p.face = 0;
            return p;
        }

        public void Save()
        {
            UnityEngine.PlayerPrefs.SetString("profile.name", name);
            UnityEngine.PlayerPrefs.SetInt("profile.color", color);
            UnityEngine.PlayerPrefs.SetInt("profile.face", face);
            UnityEngine.PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// The local player's lifetime results, which unlock the fancier hats.
    /// shortcut: kept in PlayerPrefs, so it's easy to edit by hand; move to Steam stats/achievements at launch.
    /// </summary>
    public static class Career
    {
        public static int Games => UnityEngine.PlayerPrefs.GetInt("career.games", 0);
        public static int Wins => UnityEngine.PlayerPrefs.GetInt("career.wins", 0);
        public static int BestStreak => UnityEngine.PlayerPrefs.GetInt("career.streak", 0);

        // hat index → what unlocks it (see Hats.Names); every other hat is free
        static string Need(int hat) => hat switch
        {
            4 => Wins >= 1 ? null : "WIN A GAME",          // Top Hat
            6 => Games >= 5 ? null : $"PLAY {5 - Games} MORE", // Propeller Cap
            8 => BestStreak >= 5 ? null : "5 IN A ROW",     // Wizard Hat
            9 => Wins >= 3 ? null : $"WIN {3 - Wins} MORE",  // Viking Helmet
            _ => null,
        };

        /// <summary>Null if the hat is unlocked, else a short "how to unlock" label.</summary>
        public static string LockReason(int hat) => Need(((hat % Hats.Count) + Hats.Count) % Hats.Count);

        /// <summary>Records a finished game. Returns the names of hats this game unlocked.</summary>
        public static List<string> Record(bool won, int bestStreak)
        {
            var before = new List<int>();
            for (int i = 0; i < Hats.Count; i++) if (LockReason(i) != null) before.Add(i);
            UnityEngine.PlayerPrefs.SetInt("career.games", Games + 1);
            if (won) UnityEngine.PlayerPrefs.SetInt("career.wins", Wins + 1);
            UnityEngine.PlayerPrefs.SetInt("career.streak", Math.Max(BestStreak, bestStreak));
            UnityEngine.PlayerPrefs.Save();
            return before.Where(i => LockReason(i) == null).Select(i => Hats.Names[i]).ToList();
        }
    }
}

