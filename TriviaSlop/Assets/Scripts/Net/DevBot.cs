using System;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Test helper for multiplayer on one machine. Launch a build with
    ///   TriviaSlop.exe -autojoin ABC123 [-botname Robo] [-screen-width 640 -screen-height 360 -screen-fullscreen 0]
    /// and it joins that room and answers every question after a random think time.
    /// Does nothing unless -autojoin is on the command line.
    /// </summary>
    public class DevBot : MonoBehaviour
    {
        string _code;
        int _answeredRound = -1;
        float _answerAt = -1;
        int _choice;

        public static void TryStart()
        {
            var args = Environment.GetCommandLineArgs();
            string code = Arg(args, "-autojoin");
            if (string.IsNullOrEmpty(code)) return;
            var go = new GameObject("DevBot");
            DontDestroyOnLoad(go);
            var bot = go.AddComponent<DevBot>();
            bot._code = code;
            string name = Arg(args, "-botname");
            bot.Join(string.IsNullOrEmpty(name) ? "Bot" + UnityEngine.Random.Range(10, 99) : name);
        }

        static string Arg(string[] args, string key)
        {
            int i = Array.IndexOf(args, key);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        async void Join(string name)
        {
            var profile = new Profile { name = name, color = UnityEngine.Random.Range(0, 8), face = UnityEngine.Random.Range(0, Avatar.FaceCount) };
            Debug.Log($"[DevBot] Joining {_code} as {name}");
            string err = await Net.I.JoinGame(_code, profile);
            Debug.Log(err == null ? "[DevBot] Joined" : $"[DevBot] Join failed: {err}");
            if (err == null && App.I) App.I.Show(App.I.Lobby);
        }

        void Update()
        {
            var s = Net.I ? Net.I.State : null;
            if (s == null || s.phase != Phase.Question) return;
            if (_answeredRound != s.round)
            {
                _answeredRound = s.round;
                _answerAt = Time.realtimeSinceStartup + UnityEngine.Random.Range(2f, 9f);
                // bots never see the answer (only the host knows it), so they guess
                _choice = UnityEngine.Random.Range(0, Mathf.Max(1, s.choices.Length));
            }
            if (_answerAt > 0 && Time.realtimeSinceStartup >= _answerAt)
            {
                _answerAt = -1;
                Net.I.Send(new Cmd { t = "answer", choice = _choice, elapsed = s.duration - Net.I.Remaining });
            }
        }
    }
}
