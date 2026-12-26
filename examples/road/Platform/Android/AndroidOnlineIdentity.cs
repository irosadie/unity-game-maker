using System;
using System.Threading.Tasks;
using Example.Core.Platform;
using UnityEngine;
using UnityEngine.Android;

namespace Example.Platform.Android
{
    /// <summary>Talks to Online.java in Plugins/Android/Online.androidlib.</summary>
    public sealed class AndroidOnlineIdentity : IOnlineIdentity
    {
        private const string Plugin = "com.example.online.Online";
        private const string NotificationPermission = "android.permission.POST_NOTIFICATIONS";

        private bool? _available;

        public bool Available
        {
            get
            {
                if (_available.HasValue) return _available.Value;
                using var plugin = new AndroidJavaClass(Plugin);
                _available = plugin.CallStatic<bool>("configured", AndroidApplication.currentActivity);
                return _available.Value;
            }
        }

        private const int FirstVersionThatAsks = 33; // Android 13. Older versions have no such permission.

        public bool NotificationsAllowed
        {
            get
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                return version.GetStatic<int>("SDK_INT") < FirstVersionThatAsks
                       || Permission.HasUserAuthorizedPermission(NotificationPermission);
            }
        }

        public void AskForNotifications() => Permission.RequestUserPermission(NotificationPermission);

        public Task<string> AppCheckTokenAsync() => Call("appCheckToken", withActivity: true);
        public Task<string> GoogleIdTokenAsync() => Call("googleSignIn", withActivity: true);
        public Task SignOutAsync() => Call("googleSignOut", withActivity: true);
        public Task<string> PushTokenAsync() => Call("pushToken", withActivity: false);

        private Task<string> Call(string method, bool withActivity)
        {
            var result = new Result();
            if (!Available)
            {
                result.onResult(null, "Online services are not set up.");
                return result.Task;
            }

            using var plugin = new AndroidJavaClass(Plugin);
            if (withActivity) plugin.CallStatic(method, AndroidApplication.currentActivity, result);
            else plugin.CallStatic(method, result);
            return result.Task;
        }

        /// <summary>Java calls back on one of its own threads; awaiting code continues on Unity's.</summary>
        private sealed class Result : AndroidJavaProxy
        {
            private readonly TaskCompletionSource<string> _source =
                new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Result() : base("com.example.online.Online$Callback") { }

            public Task<string> Task => _source.Task;

            // ReSharper disable once InconsistentNaming: the name of the Java method.
            public void onResult(string value, string error)
            {
                if (error == null) _source.TrySetResult(value);
                else _source.TrySetException(new InvalidOperationException(error));
            }
        }
    }
}
