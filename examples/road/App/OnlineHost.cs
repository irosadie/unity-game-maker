using System;
using System.Collections;
using System.Threading.Tasks;
using Example.Core.Platform;
using Example.Data.Online;
using UnityEngine;

namespace Example.App
{
    /// <summary>
    /// The online services, alive across scene loads. It reports the player as online while the
    /// game is on screen. Nothing here may delay or stop the game.
    /// </summary>
    internal sealed class OnlineHost : MonoBehaviour
    {
        private const string Server = "https://server.example";
        private const float BeatSeconds = 60f; // The server's presence lease lasts three of these.

        private static OnlineHost s_instance;
        private ActivityReporter _activity;

        public OnlineService Service { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_instance = null;

        public static OnlineHost For(IPlatformServices platform)
        {
            if (s_instance != null) return s_instance;

            var holder = new GameObject("Online");
            DontDestroyOnLoad(holder);
            var host = holder.AddComponent<OnlineHost>();
            var identity = platform.Identity;
            var store = new PlayerPrefsStore();
            var server = new GameServer(Server, new UnityHttpTransport(), identity);
            var session = new AccountSession(server, store);
            host.Service = new OnlineService(server, session, identity, store, Application.version);
            host._activity = new ActivityReporter(server, session, identity, store, Application.version,
                () => DateTimeOffset.UtcNow, () => Application.internetReachability != NetworkReachability.NotReachable);
            return s_instance = host;
        }

        private void Start()
        {
            if (!Service.Available) return;
            _activity.Begin();
            Run(Service.RefreshAsync());
            StartCoroutine(Beat());
        }

        // Real time, so that a paused game still counts as open.
        private IEnumerator Beat()
        {
            var wait = new WaitForSecondsRealtime(BeatSeconds);
            while (true)
            {
                Run(_activity.TickAsync());
                yield return wait;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (_activity == null || !Service.Available) return;
            if (paused)
            {
                Run(_activity.EndAsync());
                return;
            }
            _activity.Begin();
            Run(_activity.TickAsync());
            Run(Service.RefreshAsync());
        }

        /// <summary>Lets a call finish on its own. Being offline is normal, so it only goes to the log.</summary>
        public static async void Run(Task call)
        {
            try
            {
                await call;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Online: " + e.Message);
            }
        }
    }
}
