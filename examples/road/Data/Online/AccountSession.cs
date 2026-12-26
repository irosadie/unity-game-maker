using System;
using System.Threading.Tasks;
using Example.Domain.Online;
using UnityEngine;

namespace Example.Data.Online
{
    /// <summary>The signed-in player's tokens, kept on the device and renewed when the server says so.</summary>
    public sealed class AccountSession
    {
        private const string AccessKey = "access";
        private const string RefreshKey = "refresh";
        private const string IdKey = "user.id";
        private const string NameKey = "user.name";

        private readonly GameServer _server;
        private readonly IKeyValueStore _store;
        private Task _renewing;

        public AccountSession(GameServer server, IKeyValueStore store)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public event Action Changed;

        public OnlineAccount Account =>
            _store.Get(IdKey) is { Length: > 0 } id ? new OnlineAccount(id, _store.Get(NameKey)) : null;

        public async Task SignInAsync(string googleIdToken)
        {
            var body = await _server.SendAsync("POST", GameServer.GamePath + "/auth/google",
                Json.Object(("idToken", googleIdToken)));
            var data = JsonUtility.FromJson<LoginReply>(body)?.data;
            if (data?.tokens == null || data.user == null || string.IsNullOrEmpty(data.user.id))
                throw new OnlineException(0, "The sign-in reply could not be read.");
            Keep(data.tokens);
            _store.Set(IdKey, data.user.id);
            _store.Set(NameKey, data.user.name);
            Changed?.Invoke();
        }

        public async Task SignOutAsync()
        {
            try
            {
                if (Account != null) await SendAsync("POST", GameServer.GamePath + "/auth/logout");
            }
            catch (OnlineException)
            {
                // Signing out on the device still works without a connection.
            }
            Forget();
        }

        public async Task DeleteAsync()
        {
            await SendAsync("DELETE", GameServer.GamePath + "/auth/me");
            Forget();
        }

        /// <summary>A request as the signed-in player, renewing an expired token once.</summary>
        public async Task<string> SendAsync(string method, string path, string body = null, string installationKey = null)
        {
            var access = _store.Get(AccessKey);
            if (access.Length == 0) throw new OnlineException(401, "Not signed in.");
            try
            {
                return await _server.SendAsync(method, path, body, access, installationKey);
            }
            catch (OnlineException e) when (IsExpiredSession(e))
            {
                // The server replaces the refresh token on every use, so two calls must share one renewal.
                if (access == _store.Get(AccessKey))
                {
                    var renewal = _renewing ??= RenewAsync();
                    try
                    {
                        await renewal;
                    }
                    finally
                    {
                        if (_renewing == renewal) _renewing = null;
                    }
                }
                return await _server.SendAsync(method, path, body, _store.Get(AccessKey), installationKey);
            }
        }

        private static bool IsExpiredSession(OnlineException e) => e.Status == 401 && !e.Message.Contains("App Check");

        private async Task RenewAsync()
        {
            try
            {
                var body = await _server.SendAsync("POST", GameServer.GamePath + "/auth/refresh",
                    bearer: _store.Get(RefreshKey));
                var tokens = JsonUtility.FromJson<LoginReply>(body)?.data?.tokens;
                if (tokens == null || string.IsNullOrEmpty(tokens.accessToken))
                    throw new OnlineException(0, "The refresh reply could not be read.");
                Keep(tokens);
            }
            catch (OnlineException e) when (IsExpiredSession(e))
            {
                Forget();
                throw;
            }
        }

        private void Keep(TokensDto tokens)
        {
            _store.Set(AccessKey, tokens.accessToken);
            _store.Set(RefreshKey, tokens.refreshToken);
        }

        private void Forget()
        {
            var was = Account;
            _store.Set(AccessKey, null);
            _store.Set(RefreshKey, null);
            _store.Set(IdKey, null);
            _store.Set(NameKey, null);
            if (was != null) Changed?.Invoke();
        }

        [Serializable]
        private sealed class LoginReply
        {
            public LoginData data;
        }

        [Serializable]
        private sealed class LoginData
        {
            public TokensDto tokens;
            public UserDto user;
        }

        [Serializable]
        private sealed class TokensDto
        {
            public string accessToken;
            public string refreshToken;
        }

        [Serializable]
        private sealed class UserDto
        {
            public string id;
            public string name;
        }
    }
}
