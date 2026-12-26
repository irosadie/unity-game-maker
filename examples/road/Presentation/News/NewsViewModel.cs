using Example.Domain.Localization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Example.Domain.Online;
using Example.Presentation.Mvvm;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Example.Presentation.News
{
    /// <summary>The announcements from the game panel, and whether there are new ones.</summary>
    [GeneratePropertyBag]
    public sealed partial class NewsViewModel : ViewModel
    {
        private readonly IAnnouncementFeed _feed;
        private string _buttonText;
        private string _emptyText;
        private StyleEnum<DisplayStyle> _buttonDisplay;
        private StyleEnum<DisplayStyle> _notifyDisplay;
        private bool _failed;

        public NewsViewModel(IAnnouncementFeed feed)
        {
            _feed = feed ?? throw new ArgumentNullException(nameof(feed));
            // The feed outlives this screen, so this is undone in Dispose.
            _feed.Changed += Update;
            Update();
        }

        public event Action Changed;

        public IReadOnlyList<Announcement> Items => _feed.Items;

        [CreateProperty] public string ButtonText { get => _buttonText; private set => Set(ref _buttonText, value); }
        [CreateProperty] public string EmptyText { get => _emptyText; private set => Set(ref _emptyText, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> ButtonDisplay { get => _buttonDisplay; private set => Set(ref _buttonDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> NotifyDisplay { get => _notifyDisplay; private set => Set(ref _notifyDisplay, value); }

        /// <summary>The panel was opened: fetch, and count what is shown as read.</summary>
        public async Task Open()
        {
            _failed = false;
            _feed.MarkRead();
            Update();
            try
            {
                await _feed.RefreshAsync();
            }
            catch (Exception)
            {
                _failed = true;
            }
            _feed.MarkRead();
            Update();
        }

        public void AskForNotifications()
        {
            _feed.AskForNotifications();
            Update();
        }

        public override void Dispose() => _feed.Changed -= Update;

        private void Update()
        {
            var unread = _feed.Unread;
            ButtonText = unread > 0 ? Loc.T("news.unread", unread) : Loc.T("news.title");
            ButtonDisplay = _feed.Available ? DisplayStyle.Flex : DisplayStyle.None;
            NotifyDisplay = _feed.NotificationsAllowed ? DisplayStyle.None : DisplayStyle.Flex;
            EmptyText = _feed.Items.Count > 0 ? string.Empty
                : _failed ? Loc.T("news.failed") : Loc.T("news.none");
            Changed?.Invoke();
        }
    }
}
