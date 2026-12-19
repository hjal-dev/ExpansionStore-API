using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    public void ShowLocksPage()
    {
        Ui.Label(_panel, "0 means no lock.");
        _panel.Children.Add(_locks);
        ShowLocks();
    }

    private void LocksChanged()
    {
        ShowLocks();
        Edited?.Invoke();
    }

    private void ShowLocks()
    {
        _locks.Children.Clear();
        Ui.NumberField(
            _locks,
            "Player level at least (0 = no lock)",
            _offer.Level,
            0,
            delegate(int number)
            {
                _offer.Level = number;
                Edited?.Invoke();
            }
        );
        Ui.NumberField(
            _locks,
            "Only below player level (0 = no lock)",
            _offer.MaxLevel,
            0,
            delegate(int number)
            {
                _offer.MaxLevel = number;
                Edited?.Invoke();
            }
        );
        Ui.NumberField(
            _locks,
            "Prestige at least (0 = no lock)",
            _offer.Prestige,
            0,
            delegate(int number)
            {
                _offer.Prestige = number;
                Edited?.Invoke();
            }
        );
        AddHideoutLock();

        Ui.Label(_locks, "Other locks");
        foreach (TraderLine trader in _offer.Traders.ToArray())
        {
            Ui.Row(
                _locks,
                Snapshot.NameOf(_snapshot.Traders, trader.Id) + ", loyalty level",
                trader.Id,
                trader.LoyaltyLevel,
                delegate(int level)
                {
                    trader.LoyaltyLevel = level;
                    Edited?.Invoke();
                },
                delegate
                {
                    _offer.Traders.Remove(trader);
                    LocksChanged();
                }
            );
        }
        foreach (string owned in _offer.OwnedOffers.ToArray())
        {
            Ui.Row(
                _locks,
                "Owns " + OfferName(owned),
                owned,
                delegate
                {
                    _offer.OwnedOffers.Remove(owned);
                    LocksChanged();
                }
            );
        }
        ShowCustomLines(_locks, _offer.CustomLocks, _snapshot.RequirementKinds, LocksChanged);

        WrapPanel buttons = Ui.Buttons(_locks);
        Ui.Button(buttons, "+ Trader level", AddTraders);
        Ui.Button(
            buttons,
            "+ Owns an offer",
            delegate
            {
                AddOffers(_offer.OwnedOffers, LocksChanged);
            }
        );
        foreach (KindEntry kind in _snapshot.RequirementKinds)
        {
            Ui.Button(
                buttons,
                "+ " + kind.Name,
                delegate
                {
                    AddCustom(_offer.CustomLocks, kind);
                    LocksChanged();
                },
                kind.Description
            );
        }
    }

    private void AddHideoutLock()
    {
        Ui.Label(_locks, "Hideout upgrade kit (sold only while that level is the next one to build)");
        StackPanel row = new StackPanel();
        row.Orientation = Orientation.Horizontal;
        ComboBox areas = new ComboBox();
        areas.Width = 220;
        areas.Items.Add(new ComboBoxItem { Content = "None", Tag = -1 });
        foreach (AreaEntry area in _snapshot.HideoutAreas)
        {
            areas.Items.Add(new ComboBoxItem { Content = area.Name + " (max level " + area.MaxLevel + ")", Tag = area.Id });
        }
        areas.SelectedIndex = 0;
        foreach (object? entry in areas.Items)
        {
            if (entry is ComboBoxItem item && item.Tag is int id && id == _offer.HideoutArea)
            {
                areas.SelectedItem = item;
            }
        }

        TextBox level = Ui.NumberBox(
            Math.Max(1, _offer.HideoutLevel),
            1,
            delegate(int number)
            {
                if (_offer.HideoutArea >= 0)
                {
                    _offer.HideoutLevel = number;
                    Edited?.Invoke();
                }
            }
        );
        level.Width = 60;
        level.Margin = new Thickness(8, 0, 0, 0);
        areas.SelectionChanged += delegate
        {
            _offer.HideoutArea = (areas.SelectedItem as ComboBoxItem)?.Tag is int id ? id : -1;
            _offer.HideoutLevel = 0;
            if (_offer.HideoutArea >= 0 && int.TryParse(level.Text, out int number))
            {
                _offer.HideoutLevel = Math.Max(1, number);
            }
            Edited?.Invoke();
        };
        row.Children.Add(areas);
        row.Children.Add(level);
        _locks.Children.Add(row);
    }

    private void AddTraders()
    {
        foreach (PickRow row in PickNamed("Pick traders", _snapshot.Traders))
        {
            bool known = false;
            foreach (TraderLine trader in _offer.Traders)
            {
                if (trader.Id == row.Id)
                {
                    known = true;
                }
            }
            if (!known)
            {
                _offer.Traders.Add(new TraderLine { Id = row.Id, LoyaltyLevel = 2 });
            }
        }
        LocksChanged();
    }
}
