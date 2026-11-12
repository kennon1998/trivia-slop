using System;
using System.Collections.Generic;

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
}

