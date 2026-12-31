using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static partial class ProjectFiles
{
    private static JsonObject BuildContent(TabProject project)
    {
        JsonObject content = (JsonObject)project.RawContent.DeepClone();
        if (content["locale"] is not JsonObject)
        {
            content["locale"] = new JsonObject();
        }
        JsonObject locale = (JsonObject)content["locale"]!;
        if (locale["en"] is not JsonObject)
        {
            locale["en"] = new JsonObject();
        }
        JsonObject english = (JsonObject)locale["en"]!;

        HashSet<string> current = CollectIds(project);
        HashSet<string> currentText = CollectParts(project);
        currentText.UnionWith(current);
        HashSet<string> loadedText = new HashSet<string>(project.LoadedParts);
        loadedText.UnionWith(project.LoadedIds);
        RemoveOldText(locale, loadedText, currentText);

        HashSet<string> known = new HashSet<string>(project.LoadedIds);
        known.UnionWith(current);
        JsonArray menu = new JsonArray();
        JsonArray placements = new JsonArray();
        JsonArray pages = KeepUnknown(content["pages"] as JsonArray, known);
        JsonArray offers = KeepUnknown(content["offers"] as JsonArray, known);
        JsonArray prices = KeepUnknown(content["prices"] as JsonArray, known);

        foreach (TabModel tab in project.Tabs)
        {
            if (!tab.IsPlacement)
            {
                menu.Add(BuildMenu(tab));
                english["menu." + tab.Id + ".name"] = tab.Name;
                if (tab.PageId == null)
                {
                    continue;
                }
            }

            JsonArray blocks = new JsonArray();
            foreach (OfferModel offer in tab.Offers)
            {
                blocks.Add(BuildBlock(offer));
                if (offer.Linked)
                {
                    continue;
                }

                offers.Add(BuildOffer(offer, project, english));
                prices.Add(BuildPrice(offer));
                string key = "offer." + offer.Id + ".";
                english[key + "name"] = offer.Name;
                english[key + "subtitle"] = offer.Subtitle;
                english[key + "description"] = offer.Description;
                english[key + "additionalSubtitle"] = "";
                english[key + "additionalSubtitleLabel"] = offer.Badge;
            }

            JsonObject page = (JsonObject)tab.RawPage.DeepClone();
            if (tab.IsPlacement)
            {
                page["tabId"] = tab.TargetTabId;
                page["position"] = tab.AtTop ? "top" : "bottom";
                page["blocks"] = blocks;
                placements.Add(page);
            }
            else
            {
                page["id"] = tab.PageId;
                page["blocks"] = blocks;
                pages.Add(page);
            }
        }

        content["menu"] = menu;
        content["pages"] = pages;
        content["offers"] = offers;
        content["prices"] = prices;
        SetOrRemove(content, "placements", placements, placements.Count > 0);
        return content;
    }

    private static void RemoveOldText(JsonObject locale, HashSet<string> loaded, HashSet<string> current)
    {
        foreach (KeyValuePair<string, JsonNode?> language in locale)
        {
            if (language.Value is not JsonObject strings)
            {
                continue;
            }

            List<string> remove = new List<string>();
            foreach (KeyValuePair<string, JsonNode?> text in strings)
            {
                string[] parts = text.Key.Split('.');
                if (parts.Length > 2 && loaded.Contains(parts[1]) && !current.Contains(parts[1]))
                {
                    remove.Add(text.Key);
                }
            }

            foreach (string key in remove)
            {
                strings.Remove(key);
            }
        }
    }

    private static JsonArray KeepUnknown(JsonArray? list, HashSet<string> known)
    {
        JsonArray kept = new JsonArray();
        foreach (JsonNode? node in list ?? new JsonArray())
        {
            if (node is JsonObject item && !known.Contains(ItemTrees.Text(item, "id")))
            {
                kept.Add(item.DeepClone());
            }
        }

        return kept;
    }

    private static JsonObject BuildMenu(TabModel tab)
    {
        JsonObject entry = (JsonObject)tab.RawMenu.DeepClone();
        entry["id"] = tab.Id;
        entry["pageId"] = tab.PageId;
        entry["parentId"] = tab.ParentId;
        entry["nameKey"] = "menu." + tab.Id + ".name";
        entry["order"] = tab.Order;
        entry["iconUrl"] = tab.Icon?.Url ?? "";
        entry["selectedIconUrl"] = tab.SelectedIcon?.Url ?? tab.Icon?.Url ?? "";
        if (tab.Background != null)
        {
            entry["backgroundUrl"] = tab.Background.Url;
        }
        else
        {
            entry.Remove("backgroundUrl");
        }
        AddIfMissing(entry, "soundTheme", null);
        AddIfMissing(entry, "labels", new JsonArray());
        return entry;
    }

    internal static JsonObject BuildBlock(OfferModel offer)
    {
        JsonObject block = (JsonObject)offer.RawBlock.DeepClone();
        JsonObject position = new JsonObject();
        position["x"] = offer.X;
        position["y"] = offer.Y;
        block["position"] = position;
        if (offer.Linked && offer.Source == null)
        {
            return block;
        }

        OfferModel shown = offer.Shown;
        string key = "offer." + offer.Id + ".";
        string card = offer.Card?.Url ?? "";
        block["offerId"] = offer.Id;
        block["nameKey"] = key + "name";
        block["subtitleKey"] = key + "subtitle";
        block["additionalSubtitleKey"] = key + "additionalSubtitle";
        block["additionalSubtitleLabelKey"] = key + "additionalSubtitleLabel";
        block["purchasePopupImage"] = shown.Purchase?.Url ?? shown.Wide?.Url ?? card;
        JsonArray images = new JsonArray();
        images.Add(card);
        if (block["images"] is JsonArray oldImages)
        {
            for (int i = 1; i < oldImages.Count; i++)
            {
                images.Add(oldImages[i]?.DeepClone());
            }
        }
        block["images"] = images;
        if (offer.Moving != null)
        {
            block["movingImage"] = offer.Moving.Url;
            block["movingMode"] = offer.MovingRepeats ? "loop" : "hover";
        }
        else
        {
            block.Remove("movingImage");
            block.Remove("movingMode");
        }
        block["aspectRatio"] = offer.Ratio;
        block["countable"] = shown.Countable;
        AddIfMissing(block, "purchaseMethod", "INTERNAL_CURRENCY");
        if (shown.PartsEdited || !block.ContainsKey("itemsCount"))
        {
            block["itemsCount"] = shown.IsGroup ? Math.Max(1, shown.Parts.Count) : 1;
        }
        SetTag(block, shown.Tag);
        AddIfMissing(block, "scope", new JsonArray("EFT"));
        string type = ItemTrees.Text(block, "type");
        if (shown.IsGroup)
        {
            block["type"] = "BUNDLE";
        }
        else if (type.Length == 0 || type == "BUNDLE")
        {
            block["type"] = "OFFER";
        }
        return block;
    }

    private static void SetTag(JsonObject block, string tag)
    {
        JsonArray oldTags = block["tags"] as JsonArray ?? new JsonArray();
        string oldTag = oldTags.Count > 0 ? oldTags[0]?.ToString() ?? "" : "";
        if (block.ContainsKey("tags") && oldTag == tag)
        {
            return;
        }

        JsonArray tags = new JsonArray();
        if (tag.Length > 0)
        {
            tags.Add(tag);
        }
        block["tags"] = tags;
    }

    private static JsonObject BuildOffer(OfferModel offer, TabProject project, JsonObject english)
    {
        JsonObject entry = (JsonObject)offer.RawOffer.DeepClone();
        string key = "offer." + offer.Id + ".";
        string card = offer.Card?.Url ?? "";
        entry["id"] = offer.Id;
        entry["nameKey"] = key + "name";
        entry["descriptionKey"] = key + "description";
        entry["subtitleKey"] = key + "subtitle";
        entry["countable"] = offer.Countable;
        if (offer.ProductTint.Length > 0)
        {
            entry["productTint"] = offer.ProductTint;
        }
        else
        {
            entry.Remove("productTint");
        }
        JsonObject image = new JsonObject();
        image["url"] = offer.Wide?.Url ?? card;
        image["thumbUrl"] = card;
        JsonArray detailImages = new JsonArray();
        detailImages.Add(image);
        entry["detailImages"] = detailImages;
        if (offer.PicturesEdited || offer.BearVoicePreviews.Count > 0 || offer.UsecVoicePreviews.Count > 0)
        {
            SetGallery(entry, offer);
        }
        AddIfMissing(entry, "purchaseMethod", "INTERNAL_CURRENCY");
        AddIfMissing(entry, "items", new JsonArray());
        AddIfMissing(entry, "tags", new JsonArray());
        AddIfMissing(entry, "relatedOffers", new JsonArray());
        AddIfMissing(entry, "showBundleComposition", false);
        if (offer.PartsEdited)
        {
            entry["items"] = offer.IsGroup ? BuildParts(offer, project, english) : new JsonArray();
            entry["showBundleComposition"] = offer.IsGroup;
        }
        AddRelatedGroups(entry, offer, project);
        return entry;
    }

    private static void SetGallery(JsonObject entry, OfferModel offer)
    {
        JsonArray gallery = new JsonArray();
        if (offer.MorePictures.Count > 0 || offer.BearVoicePreviews.Count > 0 || offer.UsecVoicePreviews.Count > 0)
        {
            gallery.Add(GalleryPicture(offer.Wide?.Url ?? offer.Card?.Url ?? ""));
            foreach (ImageRef more in offer.MorePictures)
            {
                gallery.Add(GalleryPicture(more.Url));
            }
        }

        foreach (JsonNode? old in entry["additionalDemonstrationItems"] as JsonArray ?? new JsonArray())
        {
            string type = ItemTrees.Text(old, "type");
            if (type.Length > 0 && type != "Image" && !IsVoiceGallery(old))
            {
                gallery.Add(old!.DeepClone());
            }
        }
        AddVoiceGallery(gallery, "BEAR", offer.BearVoicePreviews);
        AddVoiceGallery(gallery, "USEC", offer.UsecVoicePreviews);
        SetOrRemove(entry, "additionalDemonstrationItems", gallery, gallery.Count > 0);
    }

    private static bool IsVoiceGallery(JsonNode? item)
    {
        string faction = ItemTrees.Text(item, "faction");
        return item?["clips"] is JsonArray && (faction == "BEAR" || faction == "USEC");
    }

    private static void AddVoiceGallery(JsonArray gallery, string faction, List<ImageRef> files)
    {
        if (files.Count == 0)
        {
            return;
        }

        JsonArray clips = new JsonArray();
        foreach (ImageRef file in files)
        {
            clips.Add(file.Url);
        }
        gallery.Add(
            new JsonObject
            {
                ["type"] = "Sound",
                ["faction"] = faction,
                ["clips"] = clips,
            }
        );
    }

    private static JsonObject GalleryPicture(string url)
    {
        JsonObject picture = new JsonObject();
        picture["type"] = "Image";
        picture["url"] = url;
        picture["imageUrl"] = url;
        picture["thumbUrl"] = url;
        return picture;
    }

    private static JsonArray BuildParts(OfferModel offer, TabProject project, JsonObject english)
    {
        JsonArray items = new JsonArray();
        foreach (PartLine part in offer.Parts)
        {
            JsonObject item = (JsonObject)part.Raw.DeepClone();
            OfferModel? source = part.Linked ? project.FindOffer(part.OfferId) : null;
            string key = "offer." + part.OfferId + ".";
            item["id"] = part.OfferId;
            if (source != null)
            {
                item["nameKey"] = key + "name";
                item["descriptionKey"] = key + "description";
                item["images"] = OnePicture(source.Card, "1:1");
            }
            else
            {
                item["nameKey"] = key + "name";
                item["descriptionKey"] = key + "description";
                english[key + "name"] = part.Name;
                english[key + "description"] = part.Description;
                item["images"] = OnePicture(part.Picture ?? offer.Card, "1:1");
            }
            SetOrRemove(item, "gives", part.Gives, part.Gives.Length > 0);
            items.Add(item);
        }

        return items;
    }

    private static JsonArray OnePicture(ImageRef? picture, string ratio)
    {
        JsonArray images = new JsonArray();
        if (picture != null)
        {
            JsonObject image = new JsonObject();
            image["aspectRatio"] = ratio;
            image["url"] = picture.Url;
            images.Add(image);
        }

        return images;
    }

    private static bool HasPart(OfferModel group, string offerId)
    {
        foreach (PartLine part in group.Parts)
        {
            if (part.Linked && part.OfferId == offerId)
            {
                return true;
            }
        }

        return false;
    }

    private static void AddRelatedGroups(JsonObject entry, OfferModel offer, TabProject project)
    {
        JsonArray related = new JsonArray();
        bool hadGroups = false;
        foreach (JsonNode? node in entry["relatedOffers"] as JsonArray ?? new JsonArray())
        {
            if (node is JsonObject old && Flag(old, "fromGroup"))
            {
                hadGroups = true;
            }
            else
            {
                related.Add(node?.DeepClone());
            }
        }

        bool addedGroups = false;
        foreach (TabModel tab in project.Tabs)
        {
            foreach (OfferModel group in tab.Offers)
            {
                if (group.Linked || !group.IsGroup || !group.PartsEdited && !hadGroups || !HasPart(group, offer.Id))
                {
                    continue;
                }

                JsonObject link = new JsonObject();
                link["id"] = group.Id;
                link["nameKey"] = "offer." + group.Id + ".name";
                link["descriptionKey"] = "offer." + group.Id + ".description";
                link["images"] = OnePicture(group.Card, group.Ratio);
                link["fromGroup"] = true;
                related.Add(link);
                addedGroups = true;
            }
        }

        if (hadGroups || addedGroups)
        {
            entry["relatedOffers"] = related;
            entry["showRelatedOffers"] = related.Count > 0;
        }
    }

    private static JsonObject BuildPrice(OfferModel offer)
    {
        JsonObject price = (JsonObject)offer.RawPrice.DeepClone();
        int before = offer.OldPrice > offer.Price ? offer.OldPrice : offer.Price;
        int oldBefore = Math.Max(Number(price, "amount", -1), Number(price, "amountWithDiscount", -1));
        bool changed = Number(price, "amountWithDiscount", -1) != offer.Price || oldBefore != before;
        price["id"] = offer.Id;
        if (changed)
        {
            price["amount"] = before;
            price["amountWithDiscount"] = offer.Price;
            price["multiplier"] = 1;
        }
        AddIfMissing(price, "status", "AVAILABLE");
        return price;
    }
}
