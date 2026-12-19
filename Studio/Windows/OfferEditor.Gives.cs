using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    public void ShowGives()
    {
        _panel.Children.Add(_rewards);
        ShowRewards();
    }

    private OfferModel? CardOf(PartLine part)
    {
        return part.Linked ? _project.FindOffer(part.OfferId) : null;
    }

    private void RewardsChanged()
    {
        if (_offer.IsGroup)
        {
            OfferTools.SyncParts(_offer, _project, _snapshot);
        }
        ShowRewards();
        CardChanged?.Invoke();
    }

    private void ShowRewards()
    {
        _rewards.Children.Clear();
        if (_offer.IsGroup)
        {
            ShowParts();
        }

        Ui.Heading(_rewards, "What the user gets");
        if (_offer.GivesNothing)
        {
            Ui.Label(_rewards, "Nothing yet.");
        }

        foreach (ItemLine line in _offer.Items.ToArray())
        {
            Ui.Row(
                _rewards,
                _snapshot.ItemName(line.Tpl),
                line.Tpl,
                line.Count,
                delegate(int count)
                {
                    line.Count = count;
                    Edited?.Invoke();
                },
                delegate
                {
                    _offer.Items.Remove(line);
                    RewardsChanged();
                }
            );
        }
        foreach (TreeLine tree in _offer.Trees.ToArray())
        {
            string name = tree.RootTpl == ItemTrees.EquipmentTpl ? "Equipment build" : _snapshot.ItemName(tree.RootTpl);
            Ui.Row(
                _rewards,
                name + " (complete, " + tree.Items.Count + " parts)",
                null,
                delegate
                {
                    _offer.Trees.Remove(tree);
                    RewardsChanged();
                }
            );
        }
        foreach (CustomizationLine line in _offer.Customizations.ToArray())
        {
            CustomizationEntry? entry = _snapshot.FindCustomization(line.Id);
            Ui.Row(
                _rewards,
                entry != null ? entry.Name + " (" + entry.Group + ")" : "Unknown style " + line.Id,
                line.Id,
                delegate
                {
                    _offer.Customizations.Remove(line);
                    RewardsChanged();
                }
            );
        }
        foreach (string token in new List<string>(_offer.Tokens.Keys))
        {
            Ui.Row(
                _rewards,
                Snapshot.NameOf(_snapshot.Tokens, token),
                null,
                _offer.Tokens[token],
                delegate(int count)
                {
                    _offer.Tokens[token] = count;
                    Edited?.Invoke();
                },
                delegate
                {
                    _offer.Tokens.Remove(token);
                    RewardsChanged();
                }
            );
        }
        if (_offer.StashRows > 0)
        {
            Ui.Row(
                _rewards,
                "Stash lines",
                null,
                _offer.StashRows,
                delegate(int count)
                {
                    _offer.StashRows = count;
                    Edited?.Invoke();
                },
                delegate
                {
                    _offer.StashRows = 0;
                    RewardsChanged();
                }
            );
        }
        if (_offer.Gift.Length > 0)
        {
            Ui.Row(
                _rewards,
                "Gift code " + _offer.Gift,
                "Works once per profile",
                delegate
                {
                    _offer.Gift = "";
                    RewardsChanged();
                }
            );
        }
        foreach (string covered in _offer.CoveredOffers.ToArray())
        {
            Ui.Row(
                _rewards,
                "Counts as owning " + OfferName(covered),
                covered,
                delegate
                {
                    _offer.CoveredOffers.Remove(covered);
                    RewardsChanged();
                }
            );
        }
        ShowFeature();
        ShowTraderUnlocks();
        ShowCustomLines(_rewards, _offer.Custom, _snapshot.RewardKinds, RewardsChanged);

        WrapPanel buttons = Ui.Buttons(_rewards);
        Ui.Button(
            buttons,
            "+ Paste ids",
            delegate
            {
                PasteAsked?.Invoke();
            },
            "Adds the ids you copied. Ctrl+V does the same"
        );
        Ui.Button(buttons, "+ Items", AddItems);
        Ui.Button(buttons, "+ Clothing, voice, head", AddClothing);
        Ui.Button(buttons, "+ Weapon or preset", AddPresets, "Complete weapons and armour");
        Ui.Button(buttons, "+ My saved build", AddBuilds, "Builds saved in your profiles");
        Ui.Button(buttons, "+ Hideout style", AddStyles);
        Ui.Button(buttons, "+ Token", AddToken);
        Ui.Button(buttons, "+ Gift code", AddGift);
        Ui.Button(
            buttons,
            "+ Stash lines",
            delegate
            {
                _offer.StashRows = Math.Max(1, _offer.StashRows);
                RewardsChanged();
            }
        );
        Ui.Button(buttons, "+ Trader unlock", AddTraderUnlock, "Unlocks a trader offer. The user still pays the trader in roubles");
        Ui.Button(buttons, "+ Feature unlock", AddFeature, "Unlocks something in your own mod. Bought once");
        Ui.Button(
            buttons,
            "+ Counts as another offer",
            delegate
            {
                AddOffers(_offer.CoveredOffers, RewardsChanged);
            },
            "The user also owns that card. Useful for bundles"
        );
        foreach (KindEntry kind in _snapshot.RewardKinds)
        {
            Ui.Button(
                buttons,
                "+ " + kind.Name,
                delegate
                {
                    AddCustom(_offer.Custom, kind);
                    RewardsChanged();
                },
                kind.Description
            );
        }

        Ui.Toggle(
            _rewards,
            "Items arrive found in raid",
            _offer.FoundInRaid,
            delegate(bool on)
            {
                _offer.FoundInRaid = on;
                Edited?.Invoke();
            },
            "Works for items added with '+ Items', not for complete weapons"
        );
        Ui.Toggle(
            _rewards,
            "Counts towards the exchange limit",
            _offer.Exchange,
            delegate(bool on)
            {
                _offer.Exchange = on;
                Edited?.Invoke();
            },
            "For offers that sell money"
        );
        Ui.TextField(
            _rewards,
            "Needs this mod (shown if it's missing)",
            _offer.RequiresMod,
            delegate(string text)
            {
                _offer.RequiresMod = text;
                Edited?.Invoke();
            }
        );
    }

    private void AddFeature()
    {
        _offer.Feature = true;
        _offer.Countable = false;
        RewardsChanged();
    }

    private void ShowFeature()
    {
        if (!_offer.Feature)
        {
            return;
        }

        Ui.Row(
            _rewards,
            "Feature unlock",
            "Your own mod checks if the user owns this card",
            delegate
            {
                _offer.Feature = false;
                RewardsChanged();
            }
        );
        if (_project.Id.Length == 0)
        {
            Ui.Label(_rewards, "Save your add-on to see the code line for your mod.");
            return;
        }

        string ids = "(\"" + _project.Id + "\", \"" + _offer.Id + "\")";
        Ui.Label(
            _rewards,
            "Your mod checks this card with ExpansionStoreClient.Owns" + ids + ". The readme of ExpansionStore-API shows how."
        );
        WrapPanel copy = Ui.Buttons(_rewards);
        Ui.Button(
            copy,
            "Copy code line",
            delegate
            {
                Clipboard.SetText("ExpansionStoreClient.Owns" + ids);
            },
            "For a BepInEx plugin. In a server mod, use store.Owns(sessionId, add-on id, card id)"
        );
    }
}
