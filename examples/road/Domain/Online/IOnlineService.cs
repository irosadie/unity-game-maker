using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Example.Domain.Progress;

namespace Example.Domain.Online
{
    /// <summary>The account and the shared time boards. The game plays fully without them.</summary>
    public interface IOnlineService
    {
        bool Available { get; }

        /// <summary>Null while playing as a guest.</summary>
        OnlineAccount Account { get; }

        event Action AccountChanged;

        /// <summary>Returns false if the player closed the account picker.</summary>
        Task<bool> SignInAsync();

        Task SignOutAsync();

        /// <summary>Removes the account and its times from the server. The save on the device stays.</summary>
        Task DeleteAccountAsync();

        Task<OnlineBoard> BoardAsync(string missionId);

        /// <summary>Sends times under a nickname. Does nothing for a guest; failures are retried another day.</summary>
        Task SubmitAsync(IEnumerable<TimeRecord> runs, string nickname);
    }

    public interface IAnnouncementFeed
    {
        bool Available { get; }
        IReadOnlyList<Announcement> Items { get; }
        int Unread { get; }
        bool NotificationsAllowed { get; }

        event Action Changed;

        Task RefreshAsync();
        void MarkRead();
        void AskForNotifications();
    }
}
