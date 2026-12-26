using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Example.Core.Platform;
using Example.Domain.Online;
using UnityEngine;

namespace Example.Data.Online
{
    /// <summary>
    /// What makes the player show up in the panel: the installation, its sessions, and a heartbeat
    /// while the game is on screen. Sessions played offline are sent the next time.
    /// </summary>
    public sealed class ActivityReporter
    {
        private const string IdKey = "install.id";
        private const string KeyKey = "install.key";
        private const string QueueKey = "session.events";
        private const int MostQueued = 100;

        private readonly GameServer _server;
        private readonly AccountSession _session;
        private readonly IOnlineIdentity _identity;
        private readonly IKeyValueStore _store;
        private readonly string _appVersion;
        private readonly Func<DateTimeOffset> _now;
        private readonly Func<bool> _connected;

        private string _sessionId;
        private DateTimeOffset _startedAt;
        private string _registeredAs;
        private Task _queue = Task.CompletedTask;
        private bool _ticking;

        public ActivityReporter(GameServer server, AccountSession session, IOnlineIdentity identity, IKeyValueStore store,
            string appVersion, Func<DateTimeOffset> now, Func<bool> connected)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _appVersion = appVersion;
            _now = now ?? throw new ArgumentNullException(nameof(now));
            _connected = connected ?? throw new ArgumentNullException(nameof(connected));
        }

        private string InstallationPath => $"{GameServer.GamePath}/installations/{InstallationId}";

        private string InstallationId => Stored(IdKey, () => Guid.NewGuid().ToString());

        private string InstallationKey => Stored(KeyKey, () =>
        {
            var bytes = new byte[32];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return string.Concat(bytes.Select(value => value.ToString("x2")));
        });

        /// <summary>The game came to the screen.</summary>
        public void Begin()
        {
            if (!_identity.Available || _sessionId != null) return;
            _sessionId = Guid.NewGuid().ToString();
            _startedAt = _now();
            Queue(new EventDto { type = "started" });
        }

        /// <summary>The game left the screen.</summary>
        public Task EndAsync()
        {
            if (_sessionId == null) return Task.CompletedTask;
            var ended = _sessionId;
            // Written down first: the app may be stopped before anything is sent.
            Queue(new EventDto
            {
                type = "ended",
                duration = (long)Math.Max(0, (_now() - _startedAt).TotalMilliseconds),
                reason = "background"
            });
            _sessionId = null;
            return InTurn(async () =>
            {
                await SendQueuedAsync();
                await _server.SendAsync("DELETE", $"{InstallationPath}/presence?session_id={ended}",
                    installationKey: InstallationKey);
            });
        }

        /// <summary>Call about once a minute while the game is on screen.</summary>
        public async Task TickAsync()
        {
            if (_sessionId == null || !_connected() || _ticking) return;
            _ticking = true;
            try
            {
                await InTurn(SendAsync);
            }
            finally
            {
                _ticking = false;
            }
        }

        private Task InTurn(Func<Task> send)
        {
            var previous = _queue;
            return _queue = Run();

            async Task Run()
            {
                await previous;
                try
                {
                    await send();
                }
                catch (OnlineException e)
                {
                    Debug.LogWarning(e.Message); // Tried again next time; a presence lease runs out by itself.
                }
            }
        }

        private async Task SendAsync()
        {
            await RegisterAsync();
            await SendQueuedAsync();
            if (_sessionId == null) return;
            var actor = _session.Account?.Id;
            var body = Json.Object(("session_id", _sessionId), ("actor_user_id", actor), ("app_version", _appVersion));
            await PostAsync(InstallationPath + "/heartbeat", body, actor != null);
        }

        // Again whenever the push address or the permission changes.
        private async Task RegisterAsync()
        {
            string push = null;
            try
            {
                push = await _identity.PushTokenAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("No push token: " + e.Message);
            }

            var body = Json.Object(
                ("platform", "android"),
                ("app_version", _appVersion),
                ("push_token", string.IsNullOrEmpty(push) ? null : push),
                ("notification_permission", _identity.NotificationsAllowed ? "granted" : "unknown"));
            if (body == _registeredAs) return;
            await _server.SendAsync("PUT", InstallationPath, body, installationKey: InstallationKey);
            _registeredAs = body;
        }

        private async Task SendQueuedAsync()
        {
            var queue = Load();
            if (queue.events.Count == 0 || !_connected()) return;
            if (_registeredAs == null) await RegisterAsync();

            var actor = _session.Account?.Id;
            // Events of an account that has since signed out are still a session, only without the name.
            var json = "{\"events\":[" + string.Join(",", queue.events.Select(item => Wire(item, actor))) + "]}";
            var named = actor != null && queue.events.Any(item => item.actor == actor);
            try
            {
                await PostAsync(InstallationPath + "/session-events/batch", json, named);
            }
            catch (OnlineException e) when (e.Status == 400 || e.Status == 422 || e.Status == 413)
            {
                Debug.LogWarning("Dropping unreadable session events. " + e.Message);
            }

            var sent = new HashSet<string>(queue.events.Select(item => item.id));
            var left = Load(); // More may have been added while waiting.
            left.events.RemoveAll(item => sent.Contains(item.id));
            Save(left);
        }

        private Task<string> PostAsync(string path, string body, bool asPlayer) =>
            asPlayer
                ? _session.SendAsync("POST", path, body, InstallationKey)
                : _server.SendAsync("POST", path, body, installationKey: InstallationKey);

        private void Queue(EventDto item)
        {
            item.id = Guid.NewGuid().ToString();
            item.session = _sessionId;
            item.at = _now().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
            item.network = _connected() ? "online" : "offline";
            item.actor = _session.Account?.Id ?? string.Empty;
            item.version = _appVersion;
            var queue = Load();
            queue.events.Add(item);
            if (queue.events.Count > MostQueued) queue.events.RemoveRange(0, queue.events.Count - MostQueued);
            Save(queue);
        }

        private static string Wire(EventDto item, string signedIn)
        {
            var ended = item.type == "ended";
            return Json.Object(
                ("event_id", item.id),
                ("session_id", item.session),
                ("event_type", item.type),
                ("occurred_at", item.at),
                ("network_state", item.network),
                ("actor_user_id", item.actor == signedIn && !string.IsNullOrEmpty(signedIn) ? signedIn : null),
                ("app_version", item.version),
                ("duration_ms", ended ? item.duration : (object)null),
                ("end_reason", ended ? item.reason : null));
        }

        private Queued Load()
        {
            var text = _store.Get(QueueKey);
            if (text.Length == 0) return new Queued();
            try
            {
                return JsonUtility.FromJson<Queued>(text) ?? new Queued();
            }
            catch (ArgumentException)
            {
                return new Queued();
            }
        }

        private void Save(Queued queue) => _store.Set(QueueKey, queue.events.Count == 0 ? null : JsonUtility.ToJson(queue));

        private string Stored(string key, Func<string> create)
        {
            var value = _store.Get(key);
            if (value.Length > 0) return value;
            value = create();
            _store.Set(key, value);
            return value;
        }

        [Serializable]
        private sealed class Queued
        {
            public List<EventDto> events = new();
        }

        [Serializable]
        private sealed class EventDto
        {
            public string id;
            public string session;
            public string type;
            public string at;
            public string network;
            public string actor;
            public string version;
            public long duration;
            public string reason;
        }
    }
}
