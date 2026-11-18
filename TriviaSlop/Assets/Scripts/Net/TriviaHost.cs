using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Authoritative game rules. Runs only on the hosting player's machine; everyone (host included)
    /// sees the game through the NetState it publishes.
    /// Flow: Lobby → Intro → Question → Reveal → Scores → (Intro …) → Podium → Lobby
    /// </summary>
    public class TriviaHost
    {
        public const int MaxPlayers = 8;
        public const float IntroTime = 3.2f;
        public const float QuestionTime = 20f;
        public const float RevealTime = 5.5f;
        public const float ScoresTime = 6f;
        public const float BrawlTime = 2.7f;
        const int SeenLimit = 3000;

        public NetState State { get; } = new NetState();
        public event Action Changed;

        Question _question;
        int _bonusRound = -1;
        float _phaseStart, _phaseEnd;
        Action _onPhaseEnd;
        readonly Dictionary<ulong, (int choice, float elapsed)> _answers = new();
        readonly HashSet<string> _seen = new();
        readonly Queue<string> _seenOrder = new();

        static float Now => Time.realtimeSinceStartup;

        // ---------------- players ----------------

        public bool CanJoin => State.players.Count(p => p.connected) < MaxPlayers;

        public void AddOrUpdate(ulong id, Cmd hello, bool isHost)
        {
            var p = State.Find(id);
            if (p == null)
            {
                if (!CanJoin) return;
                p = new PlayerInfo { id = id, isHost = isHost };
                State.players.Add(p);
            }
            p.connected = true;
            p.name = UniqueName(Sanitize(hello.name), id);
            p.face = Mathf.Clamp(hello.face, 0, Avatar.FaceCount - 1);
            p.color = FreeColor(hello.color, id);
            Publish();
        }

        public void Remove(ulong id)
        {
            var p = State.Find(id);
            if (p == null) return;
            if (State.phase == Phase.Lobby) State.players.Remove(p);
            else p.connected = false;
            _answers.Remove(id);
            if (State.phase == Phase.Question) CheckAllAnswered();
            Publish();
        }

        static string Sanitize(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length > 12) name = name.Substring(0, 12);
            return string.IsNullOrEmpty(name) ? "Player" : name;
        }

        string UniqueName(string name, ulong id)
        {
            string candidate = name;
            int n = 2;
            while (State.players.Any(p => p.id != id && string.Equals(p.name, candidate, StringComparison.OrdinalIgnoreCase)))
                candidate = $"{name} {n++}";
            return candidate;
        }

        int FreeColor(int wanted, ulong id)
        {
            var used = new HashSet<int>(State.players.Where(p => p.id != id && p.connected).Select(p => p.color));
            if (!used.Contains(wanted)) return wanted;
            for (int i = 0; i < Palette.Players.Length; i++) if (!used.Contains(i)) return i;
            return wanted;
        }

        // ---------------- commands ----------------

        public void Handle(ulong from, Cmd c)
        {
            var p = State.Find(from);
            switch (c.t)
            {
                case "answer":
                    if (State.phase != Phase.Question || p == null || _answers.ContainsKey(from)) return;
                    if (c.choice < 0 || c.choice >= State.choices.Length) return;
                    // trust the client's own timer (fair across latency), clamped to what the host saw
                    float hostElapsed = Now - _phaseStart;
                    float elapsed = Mathf.Clamp(c.elapsed, 0f, hostElapsed);
                    _answers[from] = (c.choice, elapsed);
                    p.answered = true;
                    CheckAllAnswered();
                    Publish();
                    break;

                case "rounds":
                    if (!IsHost(p) || State.phase != Phase.Lobby) return;
                    State.rounds = Mathf.Clamp(c.rounds, 3, 30);
                    Publish();
                    break;

                case "groups":
                    if (!IsHost(p) || State.phase != Phase.Lobby) return;
                    State.groups = c.groups?.Where(g => QuestionBank.Groups.Contains(g)).Distinct().ToList() ?? new List<string>();
                    Publish();
                    break;

                case "start":
                    if (!IsHost(p) || State.phase != Phase.Lobby) return;
                    StartGame();
                    break;

                case "brawls":
                    if (!IsHost(p) || State.phase != Phase.Lobby) return;
                    State.brawls = c.on;
                    Publish();
                    break;

                case "again":
                    if (!IsHost(p) || State.phase != Phase.Podium) return;
                    ToLobby();
                    break;
            }
        }

        static bool IsHost(PlayerInfo p) => p != null && p.isHost;

        // ---------------- flow ----------------

        public void Tick()
        {
            if (_onPhaseEnd != null && Now >= _phaseEnd)
            {
                var next = _onPhaseEnd;
                _onPhaseEnd = null;
                next();
            }
        }

        void SetPhase(Phase phase, float seconds, Action onEnd)
        {
            State.phase = phase;
            State.duration = seconds;
            _phaseStart = Now;
            _phaseEnd = Now + seconds;
            _onPhaseEnd = seconds > 0 ? onEnd : null;
            Publish();
        }

        void StartGame()
        {
            if (QuestionBank.All.Count == 0)
            {
                Debug.LogError("[TriviaHost] No questions loaded — run `npm run fetch-questions` in the repo root.");
                return;
            }
            State.players.RemoveAll(p => !p.connected);
            foreach (var p in State.players)
            {
                p.score = p.prevScore = p.streak = p.missStreak = p.bestStreak = p.worstMiss = 0;
                ResetRound(p);
            }
            State.round = 0;
            // surprise double-points round somewhere in the middle (Range max is exclusive: rounds 3 to rounds-2)
            _bonusRound = State.rounds >= 8 ? UnityEngine.Random.Range(3, State.rounds - 1) : -1;
            NextQuestion();
        }

        void ToLobby()
        {
            State.players.RemoveAll(p => !p.connected);
            foreach (var p in State.players)
            {
                p.score = p.prevScore = p.streak = p.missStreak = p.bestStreak = p.worstMiss = 0;
                ResetRound(p);
            }
            State.round = 0;
            State.prompt = State.category = State.difficulty = null;
            State.doublePoints = false;
            State.choices = new string[0];
            State.correctIndex = -1;
            SetPhase(Phase.Lobby, 0, null);
        }

        static void ResetRound(PlayerInfo p)
        {
            p.lostStreak = 0;
            p.answered = false;
            p.choice = -1;
            p.correct = false;
            p.gained = 0;
        }

        void NextQuestion()
        {
            State.round++;
            _question = Pick();
            _answers.Clear();
            foreach (var p in State.players) ResetRound(p);

            bool isBool = _question.type == "boolean";
            var choices = isBool
                ? new List<string> { "True", "False" }
                : Shuffle(new List<string>(_question.distractors) { _question.correct });

            State.category = _question.category;
            State.difficulty = QuestionStats.DifficultyOf(_question);
            State.doublePoints = State.round == State.rounds || State.round == _bonusRound;
            State.prompt = _question.prompt;
            State.choices = choices.ToArray();
            State.correctIndex = -1;

            SetPhase(Phase.Intro, IntroTime, () => SetPhase(Phase.Question, QuestionTime, Reveal));
        }

        Question Pick()
        {
            var groups = State.groups;
            var pool = groups.Count == 0
                ? QuestionBank.All
                : QuestionBank.All.Where(q => groups.Contains(QuestionBank.GroupOf(q))).ToList();
            if (pool.Count == 0) pool = QuestionBank.All;

            var fresh = pool.Where(q => !_seen.Contains(q.id)).ToList();
            if (fresh.Count == 0)
            {
                foreach (var q in pool) _seen.Remove(q.id);
                fresh = pool;
            }
            var pick = fresh[UnityEngine.Random.Range(0, fresh.Count)];
            _seen.Add(pick.id);
            _seenOrder.Enqueue(pick.id);
            while (_seenOrder.Count > SeenLimit) _seen.Remove(_seenOrder.Dequeue());
            return pick;
        }

        void CheckAllAnswered()
        {
            var active = State.players.Where(p => p.connected).ToList();
            if (active.Count > 0 && active.All(p => _answers.ContainsKey(p.id)))
            {
                // short beat so the last lock-in registers before the reveal
                _phaseEnd = Mathf.Min(_phaseEnd, Now + 0.8f);
            }
        }

        void Reveal()
        {
            int correctIndex = Array.IndexOf(State.choices, _question.correct);
            float mult = State.difficulty == "hard" ? 1.5f : State.difficulty == "medium" ? 1.25f : 1f;
            if (State.doublePoints) mult *= 2f;
            // comeback help: whoever is strictly last (not everyone tied) scores 1.5x
            var live = State.players.Where(p => p.connected).ToList();
            int low = live.Count > 0 ? live.Min(p => p.score) : 0;
            bool spread = live.Count > 1 && live.Max(p => p.score) > low;

            foreach (var p in State.players)
            {
                p.underdog = spread && p.connected && p.score == low;
                p.prevScore = p.score;
                bool has = _answers.TryGetValue(p.id, out var a);
                p.choice = has ? a.choice : -1;
                p.correct = has && a.choice == correctIndex;
                p.lostStreak = 0;
                if (p.correct)
                {
                    p.streak++;
                    p.missStreak = 0;
                    p.bestStreak = Mathf.Max(p.bestStreak, p.streak);
                    float speed = Mathf.Clamp01(1f - a.elapsed / QuestionTime);
                    p.gained = Mathf.RoundToInt((500f + 500f * speed) * mult * (p.underdog ? 1.5f : 1f)) + Mathf.Min(p.streak - 1, 5) * 50;
                }
                else
                {
                    p.lostStreak = p.streak;
                    p.streak = 0;
                    p.missStreak++;
                    p.worstMiss = Mathf.Max(p.worstMiss, p.missStreak);
                    p.gained = 0;
                }
                p.score += p.gained;
            }
            State.correctIndex = correctIndex;
            // no-shows count as misses. shortcut: DevBot guesses look like real players; delete question-stats.json after bot testing
            var present = State.players.Where(p => p.connected).ToList();
            QuestionStats.Record(_question.id, present.Count, present.Count(p => p.correct));
            QuestionStats.Save();
            PlanBrawl();

            bool last = State.round >= State.rounds;
            void ToScores() => SetPhase(Phase.Scores, ScoresTime, () =>
            {
                if (last) SetPhase(Phase.Podium, 0, null);
                else NextQuestion();
            });
            SetPhase(Phase.Reveal, RevealTime, () =>
            {
                if (State.brawls) SetPhase(Phase.Brawl, BrawlTime, ToScores);
                else ToScores();
            });
        }

        /// <summary>
        /// Every connected player who missed gets bonked by a random player who got it right.
        /// (Nobody right or everybody right: no hits; the arena plays a slip-up or a victory dance.)
        /// </summary>
        void PlanBrawl()
        {
            State.brawl.Clear();
            var winners = State.players.Where(p => p.connected && p.correct).Select(p => p.id).ToList();
            var losers = State.players.Where(p => p.connected && !p.correct).Select(p => p.id).ToList();
            if (winners.Count == 0 || losers.Count == 0) return;
            winners = Shuffle(winners);
            for (int i = 0; i < losers.Count; i++)
                State.brawl.Add(new BrawlHit { a = winners[i % winners.Count], v = losers[i] });
        }

        // ---------------- publish ----------------

        void Publish()
        {
            State.seq++;
            State.remaining = _onPhaseEnd != null ? Mathf.Max(0f, _phaseEnd - Now) : 0f;
            // keep choices secret until the reveal
            bool reveal = State.phase == Phase.Reveal || State.phase == Phase.Scores || State.phase == Phase.Podium;
            if (!reveal)
                foreach (var p in State.players) p.choice = -1;
            Changed?.Invoke();
        }

        static List<T> Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }
}

