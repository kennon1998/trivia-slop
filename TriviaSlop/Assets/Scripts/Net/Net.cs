using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Online layer. The hosting player creates a private session (relay network, join by code);
    /// friends join with the code. Game state travels as two named messages:
    ///   ts.state  host → clients   full NetState JSON on every change
    ///   ts.cmd    client → host    Cmd JSON (hello, answer, start, …)
    /// The host's own commands skip the network and go straight to TriviaHost.
    /// </summary>
    public class Net : MonoBehaviour
    {
        const string StateMsg = "ts.state";
        const string CmdMsg = "ts.cmd";

        public static Net I { get; private set; }

        public NetState State { get; private set; }
        public float StateReceivedAt { get; private set; }
        public bool IsHost { get; private set; }
        public bool InSession => _session != null;
        public string Code => _session?.Code ?? "";
        public ulong LocalId => _nm ? _nm.LocalClientId : 0;
        public PlayerInfo Me => State?.Find(LocalId);
        public TriviaHost Host { get; private set; }

        /// <summary>Fires on every state update (host and clients alike).</summary>
        public event Action<NetState> StateChanged;
        /// <summary>Fires when we drop out of the session without asking to (host quit, network loss).</summary>
        public event Action<string> Dropped;

        NetworkManager _nm;
        ISession _session;
        Profile _profile;
        bool _leaving;

        public static void Init()
        {
            if (I) return;
            var go = new GameObject("Net");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Net>();
            I.CreateNetworkManager();
        }

        void CreateNetworkManager()
        {
            var go = new GameObject("NetworkManager");
            go.SetActive(false);
            DontDestroyOnLoad(go);
            var transport = go.AddComponent<UnityTransport>();
            _nm = go.AddComponent<NetworkManager>();
            _nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                ConnectionApproval = false,
                EnableSceneManagement = false,
            };
            go.SetActive(true);

            _nm.OnClientStarted += OnClientStarted;
            _nm.OnClientConnectedCallback += OnClientConnected;
            _nm.OnClientDisconnectCallback += OnClientDisconnected;
            _nm.OnClientStopped += OnClientStopped;
        }

        // ---------------- services ----------------

        async Task EnsureSignedIn()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
#if UNITY_EDITOR || DEBUG
                // a fresh profile per launch lets several copies run side by side on one machine for testing
                options.SetProfile("dev" + UnityEngine.Random.Range(0, 1_000_000));
#endif
                await UnityServices.InitializeAsync(options);
            }
            while (UnityServices.State == ServicesInitializationState.Initializing) await Task.Yield();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"[Net] Signed in as {AuthenticationService.Instance.PlayerId}");
        }

        /// <summary>Creates a private 8-player room and joins it as host. Returns an error message or null.</summary>
        public async Task<string> HostGame(Profile profile)
        {
            try
            {
                _profile = profile;
                await EnsureSignedIn();
                if (!QuestionBank.Loaded) QuestionBank.Load();
                Host = new TriviaHost();
                Host.Changed += OnHostChanged;
                IsHost = true;
                var options = new SessionOptions { MaxPlayers = TriviaHost.MaxPlayers, IsPrivate = true }.WithRelayNetwork();
                _session = await MultiplayerService.Instance.CreateSessionAsync(options);
                HookSession();
                Debug.Log($"[Net] Hosting room {_session.Code}");
                // the host is a player too
                Host.AddOrUpdate(_nm.LocalClientId, Hello(), true);
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Net] Host failed: {e}");
                await Cleanup();
                return Friendly(e);
            }
        }

        /// <summary>Joins a friend's room by code. Returns an error message or null.</summary>
        public async Task<string> JoinGame(string code, Profile profile)
        {
            try
            {
                _profile = profile;
                await EnsureSignedIn();
                IsHost = false;
                Host = null;
                _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant());
                HookSession();
                Debug.Log($"[Net] Joined room {_session.Code}");
                // wait for the first state so the lobby has something to show
                float deadline = Time.realtimeSinceStartup + 10f;
                while (State == null && Time.realtimeSinceStartup < deadline) await Task.Yield();
                if (State == null) throw new Exception("The host didn't answer.");
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Net] Join failed: {e}");
                await Cleanup();
                return Friendly(e);
            }
        }

        public async Task Leave()
        {
            _leaving = true;
            await Cleanup();
            _leaving = false;
        }

        async Task Cleanup()
        {
            var s = _session;
            _session = null;
            if (Host != null) Host.Changed -= OnHostChanged;
            Host = null;
            IsHost = false;
            State = null;
            if (s != null)
            {
                try { await s.LeaveAsync(); } catch (Exception e) { Debug.LogWarning($"[Net] Leave: {e.Message}"); }
            }
            if (_nm && (_nm.IsClient || _nm.IsServer)) _nm.Shutdown();
        }

        void HookSession()
        {
            _session.RemovedFromSession += () => Drop("You were removed from the room.");
            _session.Deleted += () => Drop("The host closed the room.");
        }

        void Drop(string why)
        {
            if (_leaving || _session == null) return;
            Debug.Log($"[Net] Dropped: {why}");
            _ = Cleanup();
            Dropped?.Invoke(why);
        }

        static string Friendly(Exception e)
        {
            string m = e.Message ?? "";
            if (e is SessionException se)
            {
                string err = se.Error.ToString();
                if (err.Contains("NotFound") || m.Contains("not found")) return "No room with that code.";
                if (err.Contains("Full") || m.Contains("full")) return "That room is full (8 players).";
            }
            if (m.Contains("not found", StringComparison.OrdinalIgnoreCase)) return "No room with that code.";
            if (m.Contains("full", StringComparison.OrdinalIgnoreCase)) return "That room is full (8 players).";
            if (e is RequestFailedException || m.Contains("network", StringComparison.OrdinalIgnoreCase))
                return "Couldn't reach the game servers. Check your connection.";
            return m.Length > 0 && m.Length < 90 ? m : "Something went wrong. Try again!";
        }

        // ---------------- netcode wiring ----------------

        void OnClientStarted()
        {
            var msg = _nm.CustomMessagingManager;
            if (_nm.IsServer) msg.RegisterNamedMessageHandler(CmdMsg, OnCmdMessage);
            else msg.RegisterNamedMessageHandler(StateMsg, OnStateMessage);
        }

        void OnClientConnected(ulong clientId)
        {
            // the joining client introduces itself once its own connection is up
            if (!_nm.IsServer && clientId == _nm.LocalClientId) Send(Hello());
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (_nm.IsServer)
            {
                if (clientId != _nm.LocalClientId) Host?.Remove(clientId);
            }
            else if (clientId == _nm.LocalClientId)
            {
                Drop("Lost connection to the host.");
            }
        }

        void OnClientStopped(bool wasHost)
        {
            if (!wasHost) Drop("Lost connection to the host.");
        }

        Cmd Hello() => new Cmd { t = "hello", name = _profile.name, color = _profile.color, face = _profile.face };

        /// <summary>Sends a command to the host (or handles it directly when we are the host).</summary>
        public void Send(Cmd c)
        {
            if (IsHost)
            {
                Host?.Handle(_nm.LocalClientId, c);
                return;
            }
            if (!_nm || !_nm.IsConnectedClient) return;
            string json = JsonUtility.ToJson(c);
            using var w = new FastBufferWriter(256, Allocator.Temp, 64 * 1024);
            w.WriteValueSafe(json);
            _nm.CustomMessagingManager.SendNamedMessage(CmdMsg, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced);
        }

        void OnCmdMessage(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            Cmd c;
            try { c = JsonUtility.FromJson<Cmd>(json); }
            catch { return; }
            if (c == null || Host == null) return;
            if (c.t == "hello")
            {
                if (!Host.CanJoin && Host.State.Find(sender) == null)
                {
                    _nm.DisconnectClient(sender, "Room is full");
                    return;
                }
                Host.AddOrUpdate(sender, c, false);
            }
            else Host.Handle(sender, c);
        }

        void OnHostChanged()
        {
            // host: deliver locally, then fan out to every remote client
            var s = Host.State;
            string json = JsonUtility.ToJson(s);
            if (_nm && _nm.IsServer)
            {
                var targets = _nm.ConnectedClientsIds.Where(id => id != _nm.LocalClientId).ToList();
                if (targets.Count > 0)
                {
                    using var w = new FastBufferWriter(4096, Allocator.Temp, 512 * 1024);
                    w.WriteValueSafe(json);
                    _nm.CustomMessagingManager.SendNamedMessage(StateMsg, targets, w, NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
            Apply(JsonUtility.FromJson<NetState>(json)); // a copy, so UI can't mutate host state
        }

        void OnStateMessage(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            NetState s;
            try { s = JsonUtility.FromJson<NetState>(json); }
            catch { return; }
            if (s == null || (State != null && s.seq < State.seq)) return;
            Apply(s);
        }

        void Apply(NetState s)
        {
            State = s;
            StateReceivedAt = Time.realtimeSinceStartup;
            StateChanged?.Invoke(s);
        }

        /// <summary>Seconds left in the current phase, from the local clock.</summary>
        public float Remaining => State == null ? 0f : Mathf.Max(0f, State.remaining - (Time.realtimeSinceStartup - StateReceivedAt));

        void Update() => Host?.Tick();

        async void OnApplicationQuit()
        {
            _leaving = true;
            if (_session != null) await Cleanup();
        }
    }
}
