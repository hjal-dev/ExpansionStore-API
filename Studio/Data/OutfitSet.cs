namespace ExpansionStore.App.Data;

public class OutfitPart
{
    public CustomizationEntry? Suite { get; set; }
    public string Name { get; set; } = "";
    public int Price { get; set; } = 300;
    public string? Picture { get; set; }
    public bool SoldAlone { get; set; } = true;
}

public class OutfitSet
{
    public const string UppersTab = "6a1c7725d64b574bd0de8fb8";
    public const string LowersTab = "6a1c9b27902a0657c3b36043";
    public const string StorePlace = "store";

    public string Name { get; set; } = "";
    public int Price { get; set; } = 500;
    public string Ratio { get; set; } = "2:1";
    public string? Picture { get; set; }
    public bool First { get; set; } = true;
    public string SinglesPlace { get; set; } = "";
    public OutfitPart Top { get; } = new OutfitPart();
    public OutfitPart Bottom { get; } = new OutfitPart();

    public OfferModel AddTo(TabProject project, TabModel tab, Snapshot snapshot)
    {
        OfferModel outfit = new OfferModel();
        outfit.Name = Name;
        outfit.Subtitle = "Full outfit";
        outfit.Price = Price;
        outfit.Ratio = Ratio;
        outfit.IsGroup = true;
        outfit.PartsEdited = true;
        outfit.Countable = false;
        if (Picture != null)
        {
            outfit.Card = ImageTool.MakeCard(Picture, outfit.Shape.PixelWidth, outfit.Shape.PixelHeight, true);
            outfit.Wide = ImageTool.MakeCard(Picture, CardShape.WideWidth, CardShape.WideHeight, true);
        }

        AddPart(project, tab, outfit, Top, UppersTab, "Top");
        AddPart(project, tab, outfit, Bottom, LowersTab, "Bottom");
        OfferTools.SyncParts(outfit, project, snapshot);
        GivePicture(outfit, Top);
        GivePicture(outfit, Bottom);

        List<OfferModel> ordered = tab.InReadingOrder();
        if (First)
        {
            ordered.Insert(0, outfit);
            tab.Arrange(ordered);
        }
        else
        {
            tab.PlaceInFirstGap(outfit);
            tab.Offers.Add(outfit);
        }

        return outfit;
    }

    private void AddPart(TabProject project, TabModel tab, OfferModel outfit, OutfitPart part, string storeTabId, string subtitle)
    {
        CustomizationEntry suite = part.Suite!;
        if (!part.SoldAlone)
        {
            outfit.Customizations.Add(new CustomizationLine { Id = suite.Id, Type = suite.Type });
            return;
        }

        OfferModel card = new OfferModel();
        card.Name = part.Name.Length > 0 ? part.Name : suite.Name;
        card.Subtitle = subtitle;
        card.Price = part.Price;
        card.Countable = false;
        card.Customizations.Add(new CustomizationLine { Id = suite.Id, Type = suite.Type });
        if (part.Picture != null)
        {
            card.Card = ImageTool.MakeCard(part.Picture, card.Shape.PixelWidth, card.Shape.PixelHeight, true);
            card.Wide = ImageTool.MakeCard(part.Picture, CardShape.WideWidth, CardShape.WideHeight, true);
        }

        TabModel place = tab;
        if (SinglesPlace == StorePlace)
        {
            place = project.PlacementIn(storeTabId, false);
        }
        else if (SinglesPlace.Length > 0)
        {
            place = project.FindTab(SinglesPlace) ?? tab;
        }
        place.PlaceInFirstGap(card);
        place.Offers.Add(card);
        OfferTools.AddCardToGroup(outfit, card);
    }

    private static void GivePicture(OfferModel outfit, OutfitPart part)
    {
        foreach (PartLine line in outfit.Parts)
        {
            if (line.Gives == "style:" + part.Suite!.Id && part.Picture != null)
            {
                line.Picture = ImageTool.MakeCard(part.Picture, 700, 700, true);
            }
        }
    }
}
