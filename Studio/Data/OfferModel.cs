using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class ImageRef
{
    public string Url { get; set; } = "";
    public string? File { get; set; }
    public string? Source { get; set; }
    public bool Pending { get; set; }

    public bool Whole
    {
        get { return WholeIds.Contains(Id); }
        set
        {
            if (value)
            {
                WholeIds.Add(Id);
            }
            else
            {
                WholeIds.Remove(Id);
            }
        }
    }

    public static HashSet<string> WholeIds { get; } = new HashSet<string>();

    public static Dictionary<string, PictureAdjust> Adjusts { get; } = new Dictionary<string, PictureAdjust>();

    public PictureAdjust Adjust
    {
        get { return Adjusts.TryGetValue(Id, out PictureAdjust? adjust) ? adjust : new PictureAdjust(); }
    }

    public string Id
    {
        get { return System.IO.Path.GetFileNameWithoutExtension(Url); }
    }
}

public class PartLine
{
    public string OfferId { get; set; } = Ids.NewId();
    public bool Linked { get; set; }
    public string Gives { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public ImageRef? Picture { get; set; }
    public JsonObject Raw { get; set; } = new JsonObject();
}

public class ItemLine
{
    public string Tpl { get; set; } = "";
    public int Count { get; set; } = 1;
}

public class TreeLine
{
    public JsonArray Items { get; set; } = new JsonArray();

    public string RootTpl
    {
        get { return Items.Count > 0 ? ItemTrees.TplOf(Items[0]) : ""; }
    }
}

public class CustomizationLine
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
}

public class TraderUnlockLine
{
    public string Trader { get; set; } = "";
    public string Id { get; set; } = "";
    public bool IsItem { get; set; }
    public bool HideOnFlea { get; set; } = true;
}

public class TraderLine
{
    public string Id { get; set; } = "";
    public int LoyaltyLevel { get; set; } = 1;
}

public class CustomLine
{
    public string Kind { get; set; } = "";
    public JsonObject Data { get; set; } = new JsonObject();
}

public class OfferModel
{
    public string Id { get; set; } = Ids.NewId();
    public bool Linked { get; set; }
    public OfferModel? Source { get; set; }

    public bool IsGroup { get; set; }
    public bool PartsEdited { get; set; }
    public List<PartLine> Parts { get; set; } = new List<PartLine>();

    public string Name { get; set; } = "New offer";
    public string Subtitle { get; set; } = "";
    public string Badge { get; set; } = "";
    public string Description { get; set; } = "";
    public int Price { get; set; } = 100;
    public int OldPrice { get; set; }
    public bool RandomSale { get; set; }
    public string Tag { get; set; } = "";
    public bool Countable { get; set; } = true;
    public string ProductTint { get; set; } = "";

    public int X { get; set; }
    public int Y { get; set; }
    public string Ratio { get; set; } = "1:1";

    public ImageRef? Card { get; set; }
    public ImageRef? Wide { get; set; }
    public ImageRef? Purchase { get; set; }
    public ImageRef? Moving { get; set; }
    public bool MovingRepeats { get; set; }
    public bool PicturesEdited { get; set; }
    public List<ImageRef> MorePictures { get; set; } = new List<ImageRef>();

    public List<ImageRef> BearVoicePreviews { get; set; } = new List<ImageRef>();

    public List<ImageRef> UsecVoicePreviews { get; set; } = new List<ImageRef>();

    public List<ItemLine> Items { get; set; } = new List<ItemLine>();
    public List<TreeLine> Trees { get; set; } = new List<TreeLine>();
    public List<CustomizationLine> Customizations { get; set; } = new List<CustomizationLine>();
    public List<CustomLine> Custom { get; set; } = new List<CustomLine>();
    public Dictionary<string, int> Tokens { get; set; } = new Dictionary<string, int>();
    public List<string> CoveredOffers { get; set; } = new List<string>();
    public string Gift { get; set; } = "";
    public int StashRows { get; set; }
    public bool Feature { get; set; }
    public List<TraderUnlockLine> TraderUnlocks { get; set; } = new List<TraderUnlockLine>();
    public bool FoundInRaid { get; set; }
    public bool Exchange { get; set; }
    public string RequiresMod { get; set; } = "";

    public int Level { get; set; }
    public int MaxLevel { get; set; }
    public int Prestige { get; set; }
    public int HideoutArea { get; set; } = -1;
    public int HideoutLevel { get; set; }
    public List<TraderLine> Traders { get; set; } = new List<TraderLine>();
    public List<string> OwnedOffers { get; set; } = new List<string>();
    public List<CustomLine> CustomLocks { get; set; } = new List<CustomLine>();

    public JsonObject RawBlock { get; set; } = new JsonObject();
    public JsonObject RawOffer { get; set; } = new JsonObject();
    public JsonObject RawPrice { get; set; } = new JsonObject();
    public JsonObject RawGrant { get; set; } = new JsonObject();

    public CardShape Shape
    {
        get { return CardShape.Find(Ratio); }
    }

    public OfferModel Shown
    {
        get { return Source ?? this; }
    }

    public bool GivesNothing
    {
        get
        {
            return Items.Count == 0
                && Trees.Count == 0
                && Customizations.Count == 0
                && Custom.Count == 0
                && Tokens.Count == 0
                && CoveredOffers.Count == 0
                && Gift.Length == 0
                && StashRows == 0
                && TraderUnlocks.Count == 0
                && !Feature
                && !HasLinkedPart;
        }
    }

    private bool HasLinkedPart
    {
        get
        {
            foreach (PartLine part in Parts)
            {
                if (IsGroup && part.Linked)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
