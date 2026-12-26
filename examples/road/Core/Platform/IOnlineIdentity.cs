using System.Threading.Tasks;

namespace Example.Core.Platform
{
    /// <summary>What the game server needs from the operating system to trust this installation.</summary>
    public interface IOnlineIdentity
    {
        /// <summary>False where the online services have not been set up; the game then stays offline.</summary>
        bool Available { get; }

        /// <summary>Proof that the request comes from the real app. The server refuses every call without it.</summary>
        Task<string> AppCheckTokenAsync();

        /// <summary>Shows the account picker. Returns null if the player closed it.</summary>
        Task<string> GoogleIdTokenAsync();

        Task SignOutAsync();

        /// <summary>The address for push messages, or null if there is none yet.</summary>
        Task<string> PushTokenAsync();

        bool NotificationsAllowed { get; }

        void AskForNotifications();
    }

    /// <summary>For platforms without online services.</summary>
    public sealed class NoOnlineIdentity : IOnlineIdentity
    {
        public bool Available => false;
        public bool NotificationsAllowed => false;
        public Task<string> AppCheckTokenAsync() => Task.FromResult<string>(null);
        public Task<string> GoogleIdTokenAsync() => Task.FromResult<string>(null);
        public Task SignOutAsync() => Task.CompletedTask;
        public Task<string> PushTokenAsync() => Task.FromResult<string>(null);
        public void AskForNotifications() { }
    }
}
