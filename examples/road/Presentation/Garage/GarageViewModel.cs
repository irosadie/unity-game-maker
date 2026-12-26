using Example.Domain.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using Example.Domain.Progress;
using Example.Presentation.Mvvm;
using Unity.Properties;

namespace Example.Presentation.Garage
{
    /// <summary>One thing on the garage shelf, as shown.</summary>
    public sealed class GarageRow
    {
        public GarageRow(string id, string name, string description, string action, bool available, bool selected)
        {
            Id = id;
            Name = name;
            Description = description;
            Action = action;
            Available = available;
            Selected = selected;
        }

        public string Id { get; }
        public string Name { get; }
        public string Description { get; }

        /// <summary>What the button says.</summary>
        public string Action { get; }
        public bool Available { get; }

        /// <summary>In use now.</summary>
        public bool Selected { get; }
    }

    /// <summary>Spending coins on paint, horns, drivers, upgrades and emergency letters.</summary>
    [GeneratePropertyBag]
    public sealed partial class GarageViewModel : ViewModel
    {
        private static string Hint => Loc.T("garage.earn");

        private readonly PlayerUseCases _player;
        private string _asking; // The thing waiting for a second tap before coins are spent.
        private string _coinsText;
        private string _message = Hint;

        public GarageViewModel(PlayerUseCases player)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            Refresh();
        }

        /// <summary>The shelf or the coins changed.</summary>
        public event Action Changed;

        /// <summary>Something was bought or put on; the truck should show it.</summary>
        public event Action LoadoutChanged;

        /// <summary>A horn was picked and should be heard.</summary>
        public event Action HornPicked;

        public GarageSlot Tab { get; private set; }
        public IReadOnlyList<GarageRow> Rows { get; private set; }
        public int Coins { get; private set; }

        [CreateProperty] public string CoinsText { get => _coinsText; private set => Set(ref _coinsText, value); }
        [CreateProperty] public string Message { get => _message; private set => Set(ref _message, value); }

        public void Show(GarageSlot tab)
        {
            Tab = tab;
            _asking = null;
            Message = Hint;
            Refresh();
        }

        /// <summary>A tap on a thing's button: put it on, or buy it on the second tap.</summary>
        public void Pick(string itemId)
        {
            var item = GarageCatalog.Find(itemId);
            if (item == null) return;
            var progress = _player.Load();

            if (item.Slot != GarageSlot.Letter && progress.Owns(itemId))
            {
                _asking = null;
                _player.Equip(itemId);
                Message = Hint;
                Picked(item);
            }
            else if (progress.Coins < item.Price)
            {
                _asking = null;
                Message = Loc.T("garage.short", item.Price - progress.Coins);
            }
            else if (_asking != itemId)
            {
                _asking = itemId;
                Message = Loc.T("garage.confirm", item.Name, item.Price);
            }
            else
            {
                _asking = null;
                if (_player.Buy(itemId) == Purchase.Bought)
                {
                    Message = item.Slot == GarageSlot.Letter ? Loc.T("garage.letters_added", GarageCatalog.LetterUses) : Loc.T("garage.yours", item.Name);
                    Picked(item);
                }
            }
            Refresh();
        }

        public void Refresh()
        {
            var progress = _player.Load();
            Coins = progress.Coins;
            CoinsText = Loc.T("menu.wallet", Coins);
            Rows = GarageCatalog.Items.Where(item => item.Slot == Tab).Select(item => Row(item, progress)).ToList();
            Changed?.Invoke();
        }

        private void Picked(GarageItem item)
        {
            LoadoutChanged?.Invoke();
            if (item.Slot == GarageSlot.Horn) HornPicked?.Invoke();
        }

        private GarageRow Row(GarageItem item, PlayerProgress progress)
        {
            var asking = _asking == item.Id;
            var buy = asking ? Loc.T("garage.sure", item.Price) : Loc.T("garage.buy", item.Price);
            if (item.Slot == GarageSlot.Letter)
            {
                var full = progress.Letters + GarageCatalog.LetterUses > GarageCatalog.MostLetters;
                return new GarageRow(item.Id, item.Name, Loc.T("garage.have", item.Description, progress.Letters), full ? Loc.T("garage.full") : buy, !full, false);
            }
            if (!progress.Owns(item.Id)) return new GarageRow(item.Id, item.Name, item.Description, buy, true, false);
            if (item.Slot == GarageSlot.Upgrade) return new GarageRow(item.Id, item.Name, item.Description, Loc.T("garage.installed"), false, true);
            var used = progress.EquippedIn(item.Slot) == item.Id;
            return new GarageRow(item.Id, item.Name, item.Description, used ? Loc.T("garage.in_use") : Loc.T("garage.use"), !used, used);
        }
    }
}
