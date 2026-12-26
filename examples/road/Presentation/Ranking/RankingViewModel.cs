using Example.Domain.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Example.Domain.Delivery;
using Example.Domain.Online;
using Example.Domain.Progress;
using Example.Presentation.Mvvm;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Example.Presentation.Ranking
{
    public sealed class RankingRow
    {
        public RankingRow(int place, string name, string time, int stars, bool isMe = false)
        {
            IsMe = isMe;
            Place = place;
            Name = name;
            Time = time;
            Stars = stars;
        }

        public int Place { get; }
        public string Name { get; }
        public string Time { get; }
        public int Stars { get; }

        /// <summary>The signed-in player's own row on the shared board.</summary>
        public bool IsMe { get; }
    }

    /// <summary>The player's name and account, and the fastest runs of each level: here and online.</summary>
    [GeneratePropertyBag]
    public sealed partial class RankingViewModel : ViewModel
    {
        private readonly PlayerUseCases _player;
        private readonly IReadOnlyList<DeliveryMission> _levels;
        private string _name;
        private string _levelText;
        private string _starsText;
        private string _emptyText;
        private readonly IOnlineService _online;
        private string _accountText;
        private string _deleteText;
        private string _problem;
        private StyleEnum<DisplayStyle> _sourceDisplay;
        private StyleEnum<DisplayStyle> _signInDisplay;
        private StyleEnum<DisplayStyle> _signedInDisplay;
        private bool _busy;
        private bool _confirmingDelete;
        private int _request;

        public RankingViewModel(PlayerUseCases player, IReadOnlyList<DeliveryMission> levels, int level,
            IOnlineService online = null)
        {
            _online = online;
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _levels = levels ?? throw new ArgumentNullException(nameof(levels));
            Level = Math.Clamp(level, 0, levels.Count - 1);
            if (_online != null) _online.AccountChanged += Refresh;
            Refresh();
        }

        public event Action Changed;

        public int Level { get; private set; }
        public int LevelCount => _levels.Count;
        public IReadOnlyList<RankingRow> Rows { get; private set; }
        public bool ShowingOnline { get; private set; }

        /// <summary>The last fetch of the shared board, done when it has been shown.</summary>
        public Task Loading { get; private set; } = Task.CompletedTask;

        [CreateProperty] public string Name { get => _name; private set => Set(ref _name, value); }
        [CreateProperty] public string LevelText { get => _levelText; private set => Set(ref _levelText, value); }
        [CreateProperty] public string StarsText { get => _starsText; private set => Set(ref _starsText, value); }
        [CreateProperty] public string EmptyText { get => _emptyText; private set => Set(ref _emptyText, value); }
        [CreateProperty] public string AccountText { get => _accountText; private set => Set(ref _accountText, value); }
        [CreateProperty] public string DeleteText { get => _deleteText; private set => Set(ref _deleteText, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> SourceDisplay { get => _sourceDisplay; private set => Set(ref _sourceDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> SignInDisplay { get => _signInDisplay; private set => Set(ref _signInDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> SignedInDisplay { get => _signedInDisplay; private set => Set(ref _signedInDisplay, value); }

        public void Show(int level)
        {
            if (level < 0 || level >= _levels.Count) return;
            Level = level;
            Refresh();
        }

        public void ShowOnline(bool online)
        {
            ShowingOnline = online && _online is { Available: true };
            Refresh();
        }

        /// <summary>Times driven from now on carry this name; older ones keep theirs.</summary>
        public void Rename(string name)
        {
            _player.Rename(name);
            Refresh();
            // The shared board shows one name per player, so it takes the new one at once.
            if (_online?.Account != null) Loading = Send();
        }

        public Task SignIn() => AccountAction("Connecting...", Loc.T("ranking.sign_in_failed"), async () =>
        {
            if (await _online.SignInAsync()) await Submit();
        });

        public Task SignOut() => AccountAction("Signing out...", Loc.T("ranking.sign_out_failed"), () => _online.SignOutAsync());

        /// <summary>Asks once more before anything is removed.</summary>
        public Task DeleteAccount()
        {
            if (_busy || _online?.Account == null) return Task.CompletedTask;
            if (!_confirmingDelete)
            {
                _confirmingDelete = true;
                ShowAccount();
                return Task.CompletedTask;
            }
            return AccountAction(Loc.T("ranking.deleting"), Loc.T("ranking.delete_failed"),
                () => _online.DeleteAccountAsync());
        }

        public override void Dispose()
        {
            if (_online != null) _online.AccountChanged -= Refresh;
        }

        // The name nobody has chosen yet reads in the player's language.
        private static string Shown(string name) => name == PlayerProgress.GuestName ? Loc.T("player.guest") : name;

        public void Refresh()
        {
            var progress = _player.Load();
            Name = Shown(progress.Name);
            LevelText = Loc.T("menu.level", Level + 1, Loc.Or($"place.{_levels[Level].Id}", _levels[Level].Place));
            StarsText = Loc.T("ranking.total_stars", progress.Value(Metric.TotalStars), _levels.Count * 3);
            ShowAccount();
            var request = ++_request; // An older answer must not replace what is asked for now.
            if (!ShowingOnline)
            {
                var rows = progress.RecordsFor(_levels[Level].Id)
                    .Select((record, index) => Row(index + 1, Shown(record.Name), record.Seconds, record.Stars))
                    .ToList();
                Show(rows, rows.Count == 0 ? Loc.T("ranking.no_record") : string.Empty);
                return;
            }

            Show(new List<RankingRow>(), Loc.T("ranking.loading"));
            Loading = Load(_levels[Level].Id, request);
        }

        private async Task Load(string missionId, int request)
        {
            OnlineBoard board;
            try
            {
                board = await _online.BoardAsync(missionId);
            }
            catch (Exception)
            {
                if (request == _request) Show(new List<RankingRow>(), Loc.T("ranking.board_failed"));
                return;
            }
            if (request != _request) return;

            var rows = board.Items.Select(item => Row(item.Rank, item.Name, item.Seconds, item.Stars, item.IsMe)).ToList();
            if (board.Me != null && board.Items.All(item => !item.IsMe))
                rows.Add(Row(board.Me.Rank, board.Me.Name, board.Me.Seconds, board.Me.Stars, true));
            Show(rows, rows.Count == 0 ? Loc.T("ranking.board_empty") : string.Empty);
        }

        private async Task Submit()
        {
            var progress = _player.Load();
            await _online.SubmitAsync(progress.BestRuns(), progress.Name);
        }

        private async Task Send()
        {
            try
            {
                await Submit();
            }
            catch (Exception)
            {
                return; // Sent again the next time the game starts.
            }
            if (ShowingOnline) Refresh();
        }

        private async Task AccountAction(string working, string failed, Func<Task> action)
        {
            if (_busy || _online is not { Available: true }) return;
            _busy = true;
            _problem = working;
            _confirmingDelete = false;
            ShowAccount();
            try
            {
                await action();
                _problem = null;
            }
            catch (Exception)
            {
                _problem = failed;
            }
            _busy = false;
            Refresh();
        }

        private void ShowAccount()
        {
            var available = _online is { Available: true };
            var account = available ? _online.Account : null;
            if (account == null) _confirmingDelete = false;
            AccountText = !available
                ? Loc.T("ranking.guest")
                : _problem ?? (account == null
                    ? Loc.T("ranking.invite")
                    : Loc.T("ranking.signed_in", account.Name));
            DeleteText = _confirmingDelete ? Loc.T("ranking.delete_sure") : Loc.T("ranking.delete");
            SourceDisplay = Visible(available);
            SignInDisplay = Visible(available && account == null);
            SignedInDisplay = Visible(account != null);
        }

        private void Show(IReadOnlyList<RankingRow> rows, string empty)
        {
            Rows = rows;
            EmptyText = empty;
            Changed?.Invoke();
        }

        private static RankingRow Row(int place, string name, float seconds, int stars, bool isMe = false)
        {
            var whole = (int)Math.Round(seconds);
            return new RankingRow(place, name, $"{whole / 60}:{whole % 60:00}", stars, isMe);
        }

        private static StyleEnum<DisplayStyle> Visible(bool visible) => visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
