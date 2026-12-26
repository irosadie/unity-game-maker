using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Example.Core.Platform;
using Example.Domain.Online;
using UnityEngine;

namespace Example.Data.Online
{
    /// <summary>One request to the game panel's API, with the proof of app identity on it.</summary>
    public sealed class GameServer
    {
        public const string Game = "game-name";
        public const string GamePath = "/api/v1/games/" + Game;

        private readonly string _baseUrl;
        private readonly IHttpTransport _transport;
        private readonly IOnlineIdentity _identity;

        public GameServer(string baseUrl, IHttpTransport transport, IOnlineIdentity identity)
        {
            _baseUrl = (baseUrl ?? throw new ArgumentNullException(nameof(baseUrl))).TrimEnd('/');
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
        }

        /// <summary>Returns the reply body. Throws <see cref="OnlineException"/> for anything but success.</summary>
        public async Task<string> SendAsync(string method, string path, string body = null, string bearer = null,
            string installationKey = null)
        {
            string appCheck;
            try
            {
                appCheck = await _identity.AppCheckTokenAsync();
            }
            catch (Exception e)
            {
                throw new OnlineException(0, "App Check failed: " + e.Message);
            }

            var headers = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(appCheck)) headers["X-Firebase-AppCheck"] = appCheck;
            if (!string.IsNullOrEmpty(bearer)) headers["Authorization"] = "Bearer " + bearer;
            if (!string.IsNullOrEmpty(installationKey)) headers["X-Installation-Key"] = installationKey;

            var reply = await _transport.SendAsync(method, _baseUrl + path, headers, body);
            if (reply.Status >= 200 && reply.Status < 300) return reply.Body;
            throw new OnlineException(reply.Status, $"{method} {path} answered {reply.Status}: {Reason(reply.Body)}");
        }

        private static string Reason(string body)
        {
            try
            {
                return JsonUtility.FromJson<ErrorBody>(body)?.message ?? string.Empty;
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
        }

        [Serializable]
        private sealed class ErrorBody
        {
            public string message;
        }
    }
}
