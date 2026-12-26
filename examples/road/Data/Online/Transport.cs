using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Example.Data.Online
{
    public readonly struct HttpReply
    {
        public HttpReply(long status, string body)
        {
            Status = status;
            Body = body;
        }

        /// <summary>0 when the server was not reached.</summary>
        public long Status { get; }
        public string Body { get; }
    }

    public interface IHttpTransport
    {
        Task<HttpReply> SendAsync(string method, string url, IReadOnlyDictionary<string, string> headers, string body);
    }

    public sealed class UnityHttpTransport : IHttpTransport
    {
        private const int TimeoutSeconds = 15;

        public Task<HttpReply> SendAsync(string method, string url, IReadOnlyDictionary<string, string> headers, string body)
        {
            var request = new UnityWebRequest(url, method)
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds
            };
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            foreach (var header in headers) request.SetRequestHeader(header.Key, header.Value);

            var done = new TaskCompletionSource<HttpReply>();
            request.SendWebRequest().completed += _ =>
            {
                done.SetResult(new HttpReply(request.responseCode, request.downloadHandler.text));
                request.Dispose();
            };
            return done.Task;
        }
    }

    /// <summary>Small values that must survive a restart. They stay in the app's private storage.</summary>
    public interface IKeyValueStore
    {
        string Get(string key);

        /// <summary>Null or empty removes the key.</summary>
        void Set(string key, string value);
    }

    public sealed class PlayerPrefsStore : IKeyValueStore
    {
        private const string Prefix = "online.";

        public string Get(string key) => PlayerPrefs.GetString(Prefix + key, string.Empty);

        public void Set(string key, string value)
        {
            if (string.IsNullOrEmpty(value)) PlayerPrefs.DeleteKey(Prefix + key);
            else PlayerPrefs.SetString(Prefix + key, value);
            PlayerPrefs.Save();
        }
    }
}
