using System.IO;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static partial class ProjectFiles
{
    public static TabProject Load(string folder, SptInstall? install)
    {
        if (!File.Exists(Path.Combine(folder, "content.json")))
        {
            throw new InvalidDataException("There's no content.json in " + folder);
        }

        ProjectData data = new ProjectData();
        data.Info = ReadObject(Path.Combine(folder, "addon.json"));
        data.Content = ReadObject(Path.Combine(folder, "content.json"));
        data.Grants = ReadObject(Path.Combine(folder, "grants.json"));
        return FromData(data, folder, install, PictureKeeper.Read(folder));
    }

    public static TabProject FromData(ProjectData data, string? folder, SptInstall? install, Dictionary<string, string> originals)
    {
        TabProject project = new TabProject();
        project.Folder = folder;
        project.RawInfo = (JsonObject)data.Info.DeepClone();
        project.RawContent = (JsonObject)data.Content.DeepClone();
        project.RawGrants = (JsonObject)data.Grants.DeepClone();
        ReadInfo(project, folder ?? "");

        JsonObject english = project.RawContent["locale"]?["en"] as JsonObject ?? new JsonObject();
        Dictionary<string, JsonObject> pages = IndexById(project.RawContent["pages"] as JsonArray);
        Dictionary<string, JsonObject> offers = IndexById(project.RawContent["offers"] as JsonArray);
        Dictionary<string, JsonObject> prices = IndexById(project.RawContent["prices"] as JsonArray);
        HashSet<string> placed = new HashSet<string>();
        ImageSource images = new ImageSource(folder, install, project, originals);

        foreach (JsonNode? node in project.RawContent["menu"] as JsonArray ?? new JsonArray())
        {
            if (node is not JsonObject menu)
            {
                continue;
            }

            TabModel tab = new TabModel();
            tab.RawMenu = (JsonObject)menu.DeepClone();
            tab.Id = ItemTrees.Text(menu, "id");
            tab.Name = Localised(english, menu, "nameKey");
            tab.Order = Number(menu, "order", 100);
            string parent = ItemTrees.Text(menu, "parentId");
            tab.ParentId = parent.Length > 0 ? parent : null;
            string pageId = ItemTrees.Text(menu, "pageId");
            tab.PageId = pageId.Length > 0 ? pageId : null;
            tab.Icon = images.Read(ItemTrees.Text(menu, "iconUrl"));
            tab.SelectedIcon = images.Read(ItemTrees.Text(menu, "selectedIconUrl"));
            tab.Background = images.Read(ItemTrees.Text(menu, "backgroundUrl"));

            if (tab.PageId != null && pages.TryGetValue(tab.PageId, out JsonObject? page))
            {
                tab.RawPage = (JsonObject)page.DeepClone();
                ReadBlocks(tab, page["blocks"] as JsonArray, english, offers, prices, placed, images, project);
            }

            project.Tabs.Add(tab);
        }

        foreach (JsonNode? node in project.RawContent["placements"] as JsonArray ?? new JsonArray())
        {
            if (node is not JsonObject placement)
            {
                continue;
            }

            TabModel tab = new TabModel();
            tab.TargetTabId = ItemTrees.Text(placement, "tabId");
            tab.AtTop = ItemTrees.Text(placement, "position") == "top";
            tab.RawPage = (JsonObject)placement.DeepClone();
            ReadBlocks(tab, placement["blocks"] as JsonArray, english, offers, prices, placed, images, project);
            project.Tabs.Add(tab);
        }

        LinkOffers(project);
        project.LoadedIds = CollectIds(project);
        project.LoadedParts = CollectParts(project);
        return project;
    }

    private static void ReadBlocks(
        TabModel tab,
        JsonArray? blocks,
        JsonObject english,
        Dictionary<string, JsonObject> offers,
        Dictionary<string, JsonObject> prices,
        HashSet<string> placed,
        ImageSource images,
        TabProject project
    )
    {
        foreach (JsonNode? node in blocks ?? new JsonArray())
        {
            if (node is JsonObject block)
            {
                tab.Offers.Add(ReadOffer(block, english, offers, prices, placed, images, project));
            }
        }
    }

    private static void LinkOffers(TabProject project)
    {
        foreach (TabModel tab in project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer.Linked)
                {
                    offer.Source = project.FindOffer(offer.Id);
                }

                foreach (PartLine part in offer.Parts)
                {
                    part.Linked = project.FindOffer(part.OfferId) != null;
                }
            }
        }
    }

    private static void ReadInfo(TabProject project, string folder)
    {
        project.Id = ItemTrees.Text(project.RawInfo, "id");
        if (project.Id.Length == 0)
        {
            project.Id = Ids.Slug(Path.GetFileName(folder));
        }

        project.Name = ItemTrees.Text(project.RawInfo, "name");
        if (project.Name.Length == 0)
        {
            project.Name = Path.GetFileName(folder);
        }

        project.Author = ItemTrees.Text(project.RawInfo, "author");
        project.Description = ItemTrees.Text(project.RawInfo, "description");
        if (project.RawInfo.ContainsKey("version"))
        {
            project.Version = ItemTrees.Text(project.RawInfo, "version");
        }
        if (project.RawInfo.ContainsKey("requiresStoreVersion"))
        {
            project.RequiresStoreVersion = ItemTrees.Text(project.RawInfo, "requiresStoreVersion");
        }
    }

    private static OfferModel ReadOffer(
        JsonObject block,
        JsonObject english,
        Dictionary<string, JsonObject> offers,
        Dictionary<string, JsonObject> prices,
        HashSet<string> placed,
        ImageSource images,
        TabProject project
    )
    {
        OfferModel model = new OfferModel();
        model.RawBlock = (JsonObject)block.DeepClone();
        model.Id = ItemTrees.Text(block, "offerId");
        model.Name = Localised(english, block, "nameKey");
        model.Subtitle = Localised(english, block, "subtitleKey");
        model.Badge = Localised(english, block, "additionalSubtitleLabelKey");
        model.Ratio = block.ContainsKey("aspectRatio") ? ItemTrees.Text(block, "aspectRatio") : "1:1";
        model.X = Number(block["position"] as JsonObject, "x", 0);
        model.Y = Number(block["position"] as JsonObject, "y", 0);
        model.Countable = Flag(block, "countable");
        model.IsGroup = ItemTrees.Text(block, "type") == "BUNDLE";
        if (block["tags"] is JsonArray tags && tags.Count > 0)
        {
            model.Tag = tags[0]?.ToString() ?? "";
        }
        if (block["images"] is JsonArray cards && cards.Count > 0)
        {
            model.Card = images.Read(cards[0]?.ToString() ?? "");
        }
        model.Wide = images.Read(ItemTrees.Text(block, "purchasePopupImage"));
        model.Moving = images.Read(ItemTrees.Text(block, "movingImage"));
        model.MovingRepeats = ItemTrees.Text(block, "movingMode") == "loop";

        if (!offers.TryGetValue(model.Id, out JsonObject? offer) || !placed.Add(model.Id))
        {
            model.Linked = true;
            return model;
        }

        model.RawOffer = (JsonObject)offer.DeepClone();
        model.ProductTint = ItemTrees.Text(offer, "productTint");
        model.Description = Localised(english, offer, "descriptionKey");
        ReadPictures(model, offer, images);
        ReadParts(model, offer, english, images);

        model.Price = 0;
        if (prices.TryGetValue(model.Id, out JsonObject? price))
        {
            model.RawPrice = (JsonObject)price.DeepClone();
            model.Price = Number(price, "amountWithDiscount", 0);
            int before = Number(price, "amount", 0);
            model.OldPrice = before > model.Price ? before : 0;
        }

        if (project.RawGrants["offers"] is JsonObject grants && grants[model.Id] is JsonObject grant)
        {
            model.RawGrant = (JsonObject)grant.DeepClone();
            ReadGrant(model, grant);
        }

        return model;
    }

    private static void ReadPictures(OfferModel model, JsonObject offer, ImageSource images)
    {
        if (offer["detailImages"] is JsonArray details && details.Count > 0)
        {
            ImageRef? product = images.Read(ItemTrees.Text(details[0], "url"));
            if (product != null && model.Wide != null && product.Url != model.Wide.Url)
            {
                model.Purchase = model.Wide;
                model.Wide = product;
            }
        }

        JsonArray shown = offer["additionalDemonstrationItems"] as JsonArray ?? new JsonArray();
        foreach (JsonNode? item in shown)
        {
            if (!IsVoiceGallery(item) || item?["clips"] is not JsonArray clips)
            {
                continue;
            }

            List<ImageRef> files = ItemTrees.Text(item, "faction") == "BEAR" ? model.BearVoicePreviews : model.UsecVoicePreviews;
            foreach (JsonNode? clip in clips)
            {
                if (clip is JsonValue value && value.TryGetValue(out string? path) && path != null && images.Read(path) is ImageRef file)
                {
                    files.Add(file);
                }
            }
        }
        for (int i = 1; i < shown.Count; i++)
        {
            string type = ItemTrees.Text(shown[i], "type");
            ImageRef? picture = type == "Image" || type.Length == 0 ? images.Read(ItemTrees.Text(shown[i], "url")) : null;
            if (picture != null)
            {
                model.MorePictures.Add(picture);
            }
        }
    }

    private static void ReadParts(OfferModel model, JsonObject offer, JsonObject english, ImageSource images)
    {
        if (!model.IsGroup)
        {
            return;
        }

        foreach (JsonNode? node in offer["items"] as JsonArray ?? new JsonArray())
        {
            if (node is not JsonObject item)
            {
                continue;
            }

            PartLine part = new PartLine();
            part.Raw = (JsonObject)item.DeepClone();
            part.OfferId = ItemTrees.Text(item, "id");
            part.Gives = ItemTrees.Text(item, "gives");
            part.Name = Localised(english, item, "nameKey");
            part.Description = Localised(english, item, "descriptionKey");
            if (item["images"] is JsonArray pictures && pictures.Count > 0)
            {
                part.Picture = images.Read(ItemTrees.Text(pictures[0], "url"));
            }
            model.Parts.Add(part);
        }
    }

    private static void ReadGrant(OfferModel model, JsonObject grant)
    {
        foreach (JsonNode? item in grant["items"] as JsonArray ?? new JsonArray())
        {
            model.Items.Add(new ItemLine { Tpl = ItemTrees.Text(item, "tpl"), Count = Number(item as JsonObject, "count", 1) });
        }

        if (grant["itemTree"] is JsonArray tree)
        {
            model.Trees = ItemTrees.Split(tree);
        }

        foreach (JsonNode? item in grant["customizations"] as JsonArray ?? new JsonArray())
        {
            model.Customizations.Add(new CustomizationLine { Id = ItemTrees.Text(item, "id"), Type = ItemTrees.Text(item, "type") });
        }

        foreach (KeyValuePair<string, JsonNode?> token in grant["tokens"] as JsonObject ?? new JsonObject())
        {
            model.Tokens[token.Key] = Number(grant["tokens"] as JsonObject, token.Key, 0);
        }

        model.CoveredOffers = ReadTexts(grant["coveredOffers"] as JsonArray);
        model.Custom = ReadCustom(grant["custom"] as JsonArray);
        model.Gift = ItemTrees.Text(grant, "gift");
        model.StashRows = Number(grant, "stashRows", 0);
        model.Feature = Flag(grant, "feature");
        foreach (JsonNode? unlock in grant["traderUnlocks"] as JsonArray ?? new JsonArray())
        {
            string item = ItemTrees.Text(unlock, "item");
            model.TraderUnlocks.Add(
                new TraderUnlockLine
                {
                    Trader = ItemTrees.Text(unlock, "trader"),
                    Id = item.Length > 0 ? item : ItemTrees.Text(unlock, "offer"),
                    IsItem = item.Length > 0,
                    HideOnFlea = (unlock as JsonObject)?["hideOnFlea"]?.GetValue<bool>() != false,
                }
            );
        }
        model.RandomSale = Flag(grant, "randomSale");
        model.FoundInRaid = Flag(grant, "foundInRaid");
        model.Exchange = Flag(grant, "exchange");
        model.RequiresMod = ItemTrees.Text(grant, "requiresMod");

        if (grant["requirements"] is not JsonObject locks)
        {
            return;
        }

        model.Level = Number(locks, "level", 0);
        model.MaxLevel = Number(locks, "maxLevel", 0);
        model.Prestige = Number(locks, "prestige", 0);
        model.HideoutArea = Number(locks, "hideoutArea", -1);
        model.HideoutLevel = Number(locks, "hideoutLevel", 0);
        model.OwnedOffers = ReadTexts(locks["ownedOffers"] as JsonArray);
        model.CustomLocks = ReadCustom(locks["custom"] as JsonArray);
        foreach (JsonNode? trader in locks["traders"] as JsonArray ?? new JsonArray())
        {
            model.Traders.Add(
                new TraderLine { Id = ItemTrees.Text(trader, "id"), LoyaltyLevel = Number(trader as JsonObject, "loyaltyLevel", 1) }
            );
        }
    }

    private static List<CustomLine> ReadCustom(JsonArray? list)
    {
        List<CustomLine> lines = new List<CustomLine>();
        foreach (JsonNode? node in list ?? new JsonArray())
        {
            if (node is not JsonObject item)
            {
                continue;
            }

            CustomLine line = new CustomLine();
            line.Kind = ItemTrees.Text(item, "kind");
            line.Data = item["data"] is JsonObject data ? (JsonObject)data.DeepClone() : new JsonObject();
            lines.Add(line);
        }

        return lines;
    }

    private static List<string> ReadTexts(JsonArray? list)
    {
        List<string> texts = new List<string>();
        foreach (JsonNode? node in list ?? new JsonArray())
        {
            if (node != null)
            {
                texts.Add(node.ToString());
            }
        }

        return texts;
    }

    private static JsonObject ReadObject(string path)
    {
        if (!File.Exists(path))
        {
            return new JsonObject();
        }

        return JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject();
    }
}
