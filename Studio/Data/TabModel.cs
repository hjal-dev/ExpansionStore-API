using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class TabModel
{
    public string? TargetTabId { get; set; }
    public bool AtTop { get; set; }

    public bool IsPlacement
    {
        get { return TargetTabId != null; }
    }

    public string Key
    {
        get { return IsPlacement ? "in:" + TargetTabId + (AtTop ? ":top" : ":bottom") : Id; }
    }

    public string ShownName(Snapshot? snapshot)
    {
        if (TargetTabId == null)
        {
            return Name;
        }

        return snapshot == null ? "Store tab" : Snapshot.NameOf(snapshot.Tabs, TargetTabId);
    }

    public string Id { get; set; } = Ids.NewId();
    public string? PageId { get; set; } = Ids.NewId();
    public string? ParentId { get; set; }
    public string Name { get; set; } = "New tab";
    public int Order { get; set; } = 100;
    public ImageRef? Icon { get; set; }
    public ImageRef? SelectedIcon { get; set; }
    public ImageRef? Background { get; set; }
    public List<OfferModel> Offers { get; set; } = new List<OfferModel>();
    public JsonObject RawMenu { get; set; } = new JsonObject();
    public JsonObject RawPage { get; set; } = new JsonObject();

    public bool IsFree(OfferModel moving, int x, int y)
    {
        CardShape shape = moving.Shape;
        if (x < 0 || y < 0 || x + shape.Columns > CardShape.GridColumns)
        {
            return false;
        }

        foreach (OfferModel other in Offers)
        {
            if (other == moving)
            {
                continue;
            }

            CardShape otherShape = other.Shape;
            bool apart =
                x + shape.Columns <= other.X
                || other.X + otherShape.Columns <= x
                || y + shape.Rows <= other.Y
                || other.Y + otherShape.Rows <= y;
            if (!apart)
            {
                return false;
            }
        }

        return true;
    }

    public List<OfferModel> InReadingOrder()
    {
        List<OfferModel> ordered = new List<OfferModel>(Offers);
        ordered.Sort(
            delegate(OfferModel a, OfferModel b)
            {
                int byRow = a.Y.CompareTo(b.Y);
                return byRow != 0 ? byRow : a.X.CompareTo(b.X);
            }
        );
        return ordered;
    }

    public void MoveNextTo(OfferModel moving, OfferModel target, bool after)
    {
        if (moving == target)
        {
            return;
        }

        List<OfferModel> ordered = InReadingOrder();
        ordered.Remove(moving);
        int index = ordered.IndexOf(target);
        ordered.Insert(after ? index + 1 : index, moving);
        Arrange(ordered);
    }

    public void Arrange(List<OfferModel> ordered)
    {
        Offers.Clear();
        foreach (OfferModel offer in ordered)
        {
            PlaceInFirstGap(offer);
            Offers.Add(offer);
        }
    }

    public void PlaceInFirstGap(OfferModel offer)
    {
        for (int y = 0; ; y++)
        {
            for (int x = 0; x < CardShape.GridColumns; x++)
            {
                if (IsFree(offer, x, y))
                {
                    offer.X = x;
                    offer.Y = y;
                    return;
                }
            }
        }
    }
}
