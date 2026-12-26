using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Example.Core.Platform;
using Example.Domain.Online;
using Example.Domain.Progress;
using UnityEngine;
using UnityEngine.Networking;

namespace Example.Data.Online
{
    public sealed class OnlineService : IOnlineService, IAnnouncementFeed
    {
        private const string ReadKey = "news.read";
        private const int BoardSize = 10;

        private readonly GameServer _server;
        private readonly AccountSession _session;
        private readonly IOnlineIdentity _identity;
        private readonly IKeyValueStore _store;
        private readonly string _appVersion;
        private List<Announcement> _news = new();

        public OnlineService(GameServer server, AccountSession session, IOnlineIdentity identity, IKeyValueStore store,
            string appVersion)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _appVersion = appVersion;
            _session.Changed += () => AccountChanged?.Invoke();
        }

        public event Action AccountChanged;
        public event Action Changed;

        public bool Available => _identity.Available;
        public OnlineAccount Account => Available ? _session.Account : null;
        public IReadOnlyList<Announcement> Items => _news;
        public bool NotificationsAllowed => _identity.NotificationsAllowed;

        public int Unread
        {
            get
            {
                var read = new HashSet<string>(_store.Get(ReadKey).Split(','));
                return _news.Count(item => !read.Contains(item.Id));
            }
        }

        public async Task<bool> SignInAsync()
        {
            var token = await _identity.GoogleIdTokenAsync();
            if (string.IsNullOrEmpty(token)) return false;
            await _session.SignInAsync(token);
            return true;
        }

        public async Task SignOutAsync()
        {
            await _session.SignOutAsync();
            await _identity.SignOutAsync();
        }

        public async Task DeleteAccountAsync()
        {
            await _session.DeleteAsync();
            await _identity.SignOutAsync();
        }

        public async Task<OnlineBoard> BoardAsync(string missionId)
        {
            var path = $"{GameServer.GamePath}/leaderboard?missionId={UnityWebRequest.EscapeURL(missionId)}&limit={BoardSize}";
            string body;
            // A signed-in player also gets their own row. A guest reads the same board without it.
            if (_session.Account != null)
            {
                try
                {
                    body = await _session.SendAsync("GET", path);
                }
                catch (OnlineException e) when (e.Status == 401 && _session.Account == null)
                {
                    body = await _server.SendAsync("GET", path);
                }
            }
            else body = await _server.SendAsync("GET", path);

            var data = JsonUtility.FromJson<BoardReply>(body)?.data;
            if (data == null) throw new OnlineException(0, "The board could not be read.");
            var items = (data.items ?? new List<RowDto>()).Select(ToTime).ToList();
            return new OnlineBoard(items, data.me is { rank: > 0 } ? ToTime(data.me) : null);
        }

        public async Task SubmitAsync(IEnumerable<TimeRecord> runs, string nickname)
        {
            if (Account == null) return;
            foreach (var run in runs.ToList())
            {
                try
                {
                    await _session.SendAsync("POST", GameServer.GamePath + "/leaderboard", Json.Object(
                        ("missionId", run.MissionId),
                        ("playerName", nickname),
                        ("seconds", run.Seconds),
                        ("stars", run.Stars),
                        ("appVersion", _appVersion)));
                }
                catch (OnlineException e)
                {
                    Debug.LogWarning(e.Message);
                    // A time the server refuses must not hold back the other levels.
                    if (e.Status != 422) return;
                }
            }
        }

        public async Task RefreshAsync()
        {
            if (!Available) return;
            var body = await _server.SendAsync("GET",
                $"{GameServer.GamePath}/announcements?platform=android&app_version={UnityWebRequest.EscapeURL(_appVersion)}");
            var data = JsonUtility.FromJson<FeedReply>(body)?.data;
            if (data == null) return;
            _news = (data.announcements ?? new List<NewsDto>())
                .Select(item => new Announcement(item.id, item.title, item.body))
                .ToList();
            Changed?.Invoke();
        }

        public void MarkRead()
        {
            if (Unread == 0) return;
            _store.Set(ReadKey, string.Join(",", _news.Select(item => item.Id)));
            Changed?.Invoke();
        }

        public void AskForNotifications() => _identity.AskForNotifications();

        private static OnlineTime ToTime(RowDto row) => new(row.rank, row.name, row.seconds, row.stars, row.isMe);

        [Serializable]
        private sealed class BoardReply
        {
            public BoardData data;
        }

        [Serializable]
        private sealed class BoardData
        {
            public List<RowDto> items;
            public RowDto me;
        }

        [Serializable]
        private sealed class RowDto
        {
            public int rank;
            public string name;
            public float seconds;
            public int stars;
            public bool isMe;
        }

        [Serializable]
        private sealed class FeedReply
        {
            public FeedData data;
        }

        [Serializable]
        private sealed class FeedData
        {
            public List<NewsDto> announcements;
        }

        [Serializable]
        private sealed class NewsDto
        {
            public string id;
            public string title;
            public string body;
        }
    }
}
