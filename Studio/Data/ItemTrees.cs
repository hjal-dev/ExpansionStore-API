using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static class Ids
{
    public static string NewId()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
    }

    public static bool IsValid(string id)
    {
        if (id.Length != 24)
        {
            return false;
        }

        foreach (char letter in id)
        {
            if (!Uri.IsHexDigit(letter))
            {
                return false;
            }
        }

        return true;
    }

    public static string Slug(string text)
    {
        string slug = "";
        foreach (char letter in text.ToLowerInvariant())
        {
            if ((letter >= 'a' && letter <= 'z') || (letter >= '0' && letter <= '9'))
            {
                slug += letter;
            }
            else if (slug.Length > 0 && !slug.EndsWith("-"))
            {
                slug += "-";
            }
        }

        slug = slug.Trim('-');
        return slug.Length > 0 ? slug : "tab";
    }
}

public static class ItemTrees
{
    public const string EquipmentTpl = "55d7217a4bdc2d86028b456d";

    public static string TplOf(JsonNode? item)
    {
        return Text(item, "_tpl");
    }

    public static string Text(JsonNode? node, string name)
    {
        if (node is JsonObject item && item[name] is JsonValue value && value.TryGetValue(out string? text))
        {
            return text ?? "";
        }

        return "";
    }

    public static JsonArray WithFreshIds(JsonArray source)
    {
        Dictionary<string, string> newIds = new Dictionary<string, string>();
        foreach (JsonNode? item in source)
        {
            newIds[Text(item, "_id")] = Ids.NewId();
        }

        JsonArray copy = new JsonArray();
        foreach (JsonNode? item in source)
        {
            if (item is not JsonObject original)
            {
                continue;
            }

            JsonObject clone = (JsonObject)original.DeepClone();
            clone["_id"] = newIds[Text(original, "_id")];
            string parent = Text(original, "parentId");
            if (parent.Length > 0 && newIds.TryGetValue(parent, out string? newParent))
            {
                clone["parentId"] = newParent;
            }
            else
            {
                clone.Remove("parentId");
                clone.Remove("slotId");
                clone.Remove("location");
            }
            copy.Add(clone);
        }

        return copy;
    }

    public static List<TreeLine> Split(JsonArray all)
    {
        Dictionary<string, string> parents = new Dictionary<string, string>();
        foreach (JsonNode? item in all)
        {
            parents[Text(item, "_id")] = Text(item, "parentId");
        }

        List<string> rootOrder = new List<string>();
        Dictionary<string, TreeLine> trees = new Dictionary<string, TreeLine>();
        foreach (JsonNode? item in all)
        {
            string root = Text(item, "_id");
            int steps = 0;
            while (parents.TryGetValue(root, out string? parent) && parents.ContainsKey(parent) && steps < 100)
            {
                root = parent;
                steps++;
            }

            if (!trees.TryGetValue(root, out TreeLine? tree))
            {
                tree = new TreeLine();
                trees[root] = tree;
                rootOrder.Add(root);
            }

            if (Text(item, "_id") == root)
            {
                tree.Items.Insert(0, item!.DeepClone());
            }
            else
            {
                tree.Items.Add(item?.DeepClone());
            }
        }

        List<TreeLine> result = new List<TreeLine>();
        foreach (string root in rootOrder)
        {
            result.Add(trees[root]);
        }

        return result;
    }
}
