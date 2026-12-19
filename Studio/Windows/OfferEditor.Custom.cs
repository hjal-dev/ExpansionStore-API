using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    private void AddOffers(List<string> into, Action changed)
    {
        List<PickRow> rows = new List<PickRow>();
        HashSet<string> seen = new HashSet<string>();
        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer != _offer && !offer.Linked && seen.Add(offer.Id))
                {
                    rows.Add(
                        new PickRow
                        {
                            Id = offer.Id,
                            Name = offer.Name,
                            Group = "This add-on",
                            Note = offer.Price + " TC",
                        }
                    );
                }
            }
        }
        foreach (OfferEntry offer in _snapshot.Offers)
        {
            if (offer.AddonId != _project.Id && seen.Add(offer.Id))
            {
                rows.Add(
                    new PickRow
                    {
                        Id = offer.Id,
                        Name = offer.Name,
                        Group = "Store",
                        Note = offer.Price + " TC",
                    }
                );
            }
        }

        foreach (PickRow row in Pick("Pick offers", rows))
        {
            if (!into.Contains(row.Id))
            {
                into.Add(row.Id);
            }
        }
        changed();
    }

    private string OfferName(string id)
    {
        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer.Id == id && !offer.Linked)
                {
                    return offer.Name;
                }
            }
        }

        return Snapshot.NameOf(_snapshot.Offers, id);
    }

    private static void AddCustom(List<CustomLine> into, KindEntry kind)
    {
        CustomLine line = new CustomLine();
        line.Kind = kind.Id;
        foreach (FieldEntry field in kind.Fields)
        {
            if (field.Type == "toggle")
            {
                line.Data[field.Id] = field.Default == "true";
            }
            else if (field.Type == "number")
            {
                double.TryParse(field.Default, NumberStyles.Float, CultureInfo.InvariantCulture, out double number);
                line.Data[field.Id] = number;
            }
            else
            {
                line.Data[field.Id] = field.Default;
            }
        }
        into.Add(line);
    }

    private void ShowCustomLines(Panel into, List<CustomLine> lines, List<KindEntry> kinds, Action changed)
    {
        foreach (CustomLine line in lines.ToArray())
        {
            KindEntry? kind = null;
            foreach (KindEntry candidate in kinds)
            {
                if (candidate.Id == line.Kind)
                {
                    kind = candidate;
                }
            }

            StackPanel fields = Ui.Box(into);
            Ui.Row(
                fields,
                kind != null ? kind.Name : line.Kind + " (its mod isn't installed)",
                kind?.Description,
                delegate
                {
                    lines.Remove(line);
                    changed();
                }
            );

            if (kind != null)
            {
                foreach (FieldEntry field in kind.Fields)
                {
                    AddField(fields, field, line.Data, changed);
                }
            }
        }
    }

    private void AddField(Panel into, FieldEntry field, JsonObject data, Action changed)
    {
        string text = ItemTrees.Text(data, field.Id);
        string label = field.Help.Length > 0 ? field.Name + " (" + field.Help + ")" : field.Name;

        if (field.Type == "toggle")
        {
            bool on = data[field.Id] is JsonNode node && node.GetValueKind() == JsonValueKind.True;
            Ui.Toggle(
                into,
                label,
                on,
                delegate(bool value)
                {
                    data[field.Id] = value;
                    Edited?.Invoke();
                }
            );
            return;
        }

        if (field.Type == "number")
        {
            string current = data[field.Id]?.ToJsonString() ?? "0";
            Ui.TextField(
                into,
                label,
                current,
                delegate(string value)
                {
                    if (
                        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                        && double.IsFinite(number)
                    )
                    {
                        data[field.Id] = number;
                        Edited?.Invoke();
                    }
                }
            );
            return;
        }

        if (field.Type == "choice")
        {
            Ui.Label(into, label);
            ComboBox choices = new ComboBox();
            foreach (string option in field.Options)
            {
                choices.Items.Add(option);
            }
            choices.SelectedItem = text;
            choices.SelectionChanged += delegate
            {
                data[field.Id] = choices.SelectedItem as string ?? "";
                Edited?.Invoke();
            };
            into.Children.Add(choices);
            return;
        }

        if (field.Type == "item" || field.Type == "trader" || field.Type == "quest")
        {
            Ui.Label(into, label);
            string shown = "Pick...";
            if (text.Length > 0)
            {
                shown =
                    field.Type == "item"
                        ? _snapshot.ItemName(text)
                        : Snapshot.NameOf(field.Type == "trader" ? _snapshot.Traders : _snapshot.Quests, text);
            }
            Ui.Button(
                into,
                shown,
                delegate
                {
                    string? picked = PickOne(field.Type);
                    if (picked != null)
                    {
                        data[field.Id] = picked;
                        changed();
                    }
                }
            );
            return;
        }

        Ui.TextField(
            into,
            label,
            text,
            delegate(string value)
            {
                data[field.Id] = value;
                Edited?.Invoke();
            }
        );
    }

    private string? PickOne(string type)
    {
        if (type == "item")
        {
            List<LibraryEntry> items = ItemBrowser.Ask(_owner, _snapshot, _install, "Pick an item", ItemLibrary.Items, "", true);
            return items.Count > 0 ? items[0].Id : null;
        }

        List<PickRow> picked =
            type == "trader" ? PickNamed("Pick a trader", _snapshot.Traders) : PickNamed("Pick a task", _snapshot.Quests);
        return picked.Count > 0 ? picked[0].Id : null;
    }

    private List<PickRow> PickNamed(string title, IEnumerable<NamedEntry> entries)
    {
        List<PickRow> rows = new List<PickRow>();
        foreach (NamedEntry entry in entries)
        {
            rows.Add(new PickRow { Id = entry.Id, Name = entry.Name });
        }

        return Pick(title, rows);
    }

    private List<PickRow> Pick(string title, List<PickRow> rows, StoreArt? art = null)
    {
        ListPicker picker = new ListPicker(title, rows, art);
        picker.Owner = _owner;
        return picker.ShowDialog() == true ? picker.Picked : new List<PickRow>();
    }
}
