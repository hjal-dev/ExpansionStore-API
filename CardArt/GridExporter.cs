using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using JsonType;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SPT.Common.Http;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public class GridCell
    {
        [JsonProperty("id")]
        public string Id = "";

        [JsonProperty("tpl")]
        public string Tpl = "";

        [JsonProperty("name")]
        public string Name = "";

        [JsonProperty("fullName")]
        public string FullName = "";

        [JsonProperty("w")]
        public int Width;

        [JsonProperty("h")]
        public int Height;

        [JsonProperty("color")]
        public string Color = "";

        [JsonProperty("value")]
        public string Value = "";

        [JsonProperty("valueColor")]
        public string ValueColor = "";

        [JsonProperty("label")]
        public string Label = "";

        [JsonProperty("image")]
        public string Image = "";
    }

    public static class GridExporter
    {
        private const int PIXELS_PER_CELL = 126;

        public static string GridFolder
        {
            get { return Path.Combine(CardArtExporter.ExportFolder, "grid"); }
        }

        public static async Task<string> ExportGiftsAsync(Action<string> progress)
        {
            if (!Singleton<ItemFactory>.Instantiated || !Singleton<ItemIconCreator>.Instantiated)
            {
                throw new InvalidOperationException("open the main menu first");
            }

            JObject answer = JObject.Parse(RequestHandler.PostJson("/expansionstore/debug/giftitems", "{}"));
            JArray gifts = answer["gifts"] as JArray;
            if (gifts == null)
            {
                throw new InvalidOperationException("no answer. Is the server mod up to date?");
            }

            Directory.CreateDirectory(GridFolder);
            Dictionary<string, List<GridCell>> result = new Dictionary<string, List<GridCell>>();
            HashSet<string> written = new HashSet<string>();
            int items = 0;
            int failed = 0;

            for (int i = 0; i < gifts.Count; i++)
            {
                string code = (string)gifts[i]["gift"];
                progress("Gift pack " + (i + 1) + " of " + gifts.Count + " (" + code + ")...");

                List<GridCell> cells = new List<GridCell>();
                foreach (List<JObject> tree in SplitTrees((JArray)gifts[i]["items"]))
                {
                    string template = (string)tree[0]["_tpl"];
                    try
                    {
                        Item item = BuildItem(tree);
                        GridCell cell = Describe(item);
                        cell.Image = ImageName(tree);
                        if (written.Add(cell.Image))
                        {
                            await SaveIconAsync(item, cell);
                        }
                        cells.Add(cell);
                        items++;
                    }
                    catch (Exception error)
                    {
                        failed++;
                        CardArtPlugin.Log.LogWarning("grid picture failed for " + template + " in " + code + ": " + error);
                    }
                }
                result[code] = cells;
            }

            File.WriteAllText(Path.Combine(GridFolder, "grid.json"), JsonConvert.SerializeObject(result, Formatting.Indented));
            string text = gifts.Count + " gift packs, " + items + " items, " + written.Count + " pictures";
            if (failed > 0)
            {
                text += ", " + failed + " failed. See the BepInEx log";
            }
            CardArtPlugin.Log.LogInfo("grid export: " + text);
            return text;
        }

        private static List<List<JObject>> SplitTrees(JArray items)
        {
            Dictionary<string, JObject> byId = new Dictionary<string, JObject>();
            foreach (JToken token in items)
            {
                byId[(string)token["_id"]] = (JObject)token;
            }

            Dictionary<string, List<JObject>> trees = new Dictionary<string, List<JObject>>();
            List<List<JObject>> ordered = new List<List<JObject>>();
            foreach (JObject item in byId.Values)
            {
                if (ParentIn(byId, item) == null)
                {
                    List<JObject> tree = new List<JObject>();
                    tree.Add(item);
                    trees[(string)item["_id"]] = tree;
                    ordered.Add(tree);
                }
            }

            foreach (JObject item in byId.Values)
            {
                JObject parent = ParentIn(byId, item);
                if (parent == null)
                {
                    continue;
                }

                JObject root = parent;
                int guard = 0;
                while (ParentIn(byId, root) != null && guard < 50)
                {
                    root = ParentIn(byId, root);
                    guard++;
                }

                List<JObject> tree;
                if (trees.TryGetValue((string)root["_id"], out tree))
                {
                    tree.Add(item);
                }
            }

            return ordered;
        }

        private static JObject ParentIn(Dictionary<string, JObject> byId, JObject item)
        {
            string parentId = (string)item["parentId"];
            JObject parent;
            if (parentId == null || !byId.TryGetValue(parentId, out parent))
            {
                return null;
            }

            return parent;
        }

        public static Item BuildItem(List<JObject> tree)
        {
            List<FlatItem> flat = new List<FlatItem>();
            for (int i = 0; i < tree.Count; i++)
            {
                JObject source = tree[i];
                FlatItem item = new FlatItem();
                item._id = new MongoID((string)source["_id"]);
                item._tpl = new MongoID((string)source["_tpl"]);
                if (i > 0)
                {
                    item.parentId = new MongoID((string)source["parentId"]);
                    item.slotId = (string)source["slotId"];
                    item.location = Unparsed(source["location"]);
                }
                item.upd = Unparsed(source["upd"]);
                flat.Add(item);
            }

            string rootId = (string)tree[0]["_id"];
            ItemFactory.FlatItemsToResultTree built = Singleton<ItemFactory>.Instance.FlatItemsToTree(flat.ToArray(), true);
            Item root;
            if (!built.Items.TryGetValue(rootId, out root))
            {
                throw new InvalidOperationException("the game doesn't know this item");
            }

            return root;
        }

        private static UnparsedData Unparsed(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
            {
                return null;
            }

            UnparsedData data = new UnparsedData();
            data.JToken = token;
            return data;
        }

        private static GridCell Describe(Item item)
        {
            IntVec2 size = item.CalculateCellSize();
            GridCell cell = new GridCell();
            cell.Id = item.Id;
            cell.Tpl = item.TemplateId.ToString();
            cell.Name = item.ShortName.Localized();
            cell.FullName = CardArtExporter.ItemName(item);
            cell.Width = size.X;
            cell.Height = size.Y;
            cell.Color = "#" + ColorUtility.ToHtmlStringRGB(item.BackgroundColor.ToColor());
            AddValue(item, cell);
            return cell;
        }

        private static void AddValue(Item item, GridCell cell)
        {
            if (item.StackObjectsCount > 1)
            {
                SetValue(cell, item.StackObjectsCount.ToString(), "#dadabc");
            }

            Weapon weapon = item as Weapon;
            if (weapon != null)
            {
                cell.Label = weapon.AmmoCaliber.Localized();
                Magazine loaded = weapon.GetCurrentMagazine();
                if (loaded != null)
                {
                    SetValue(cell, loaded.Count + "/" + loaded.MaxCount, "#dadabc");
                }
                return;
            }

            ArmorComponent armor;
            ArmorHolderComponent holder;
            if (item.TryGetItemComponent<ArmorComponent>(out armor) || item.TryGetItemComponent<ArmorHolderComponent>(out holder))
            {
                float durability = 0f;
                float maximum = 0f;
                foreach (RepairableComponent part in item.GetItemComponentsInChildren<RepairableComponent>())
                {
                    durability += part.Durability;
                    maximum += part.MaxDurability;
                }
                if (maximum > 0f)
                {
                    SetValue(cell, Mathf.Round(durability) + "/" + Mathf.Round(maximum), "#ffffff");
                }
                return;
            }

            SideEffectComponent sideEffect = item.GetItemComponent<SideEffectComponent>();
            MedKitComponent medKit = item.GetItemComponent<MedKitComponent>();
            FoodDrinkComponent food = item.GetItemComponent<FoodDrinkComponent>();
            ResourceComponent resource = item.GetItemComponent<ResourceComponent>();
            KeyComponent key = item.GetItemComponent<KeyComponent>();
            Magazine magazine = item as Magazine;
            AmmoBox ammoBox = item as AmmoBox;
            RepairKit repairKit = item as RepairKit;

            if (sideEffect != null && sideEffect.Value > 0f)
            {
                SetValue(cell, (int)sideEffect.Value + "/" + sideEffect.MaxResource, "#009225");
            }
            else if (magazine != null)
            {
                SetValue(cell, magazine.Count + "/" + magazine.MaxCount, "#dadabc");
            }
            else if (ammoBox != null)
            {
                SetValue(cell, ammoBox.Count + "/" + ammoBox.MaxCount, "#dadabc");
            }
            else if (medKit != null)
            {
                SetValue(cell, Mathf.RoundToInt(medKit.HpResource) + "/" + Mathf.RoundToInt(medKit.MaxHpResource), "#ff5335");
            }
            else if (food != null && food.MaxResource > 1f)
            {
                SetValue(cell, Mathf.RoundToInt(food.HpPercent) + "/" + Mathf.RoundToInt(food.MaxResource), "#ff5335");
            }
            else if (resource != null && resource.MaxResource > 0f)
            {
                SetValue(cell, (int)resource.Value + "/" + resource.MaxResource, "#dadabc");
            }
            else if (key != null && key.Template.MaximumNumberOfUsage > 0)
            {
                int uses = key.Template.MaximumNumberOfUsage;
                SetValue(cell, (uses - key.NumberOfUsages) + "/" + uses, "#ff5335");
            }
            else if (repairKit != null)
            {
                SetValue(cell, Mathf.RoundToInt(repairKit.Resource) + "/" + repairKit.MaxRepairResource, "#ffffff");
            }
        }

        private static void SetValue(GridCell cell, string value, string color)
        {
            cell.Value = value;
            cell.ValueColor = color;
        }

        private static string ImageName(List<JObject> tree)
        {
            List<string> parts = new List<string>();
            foreach (JObject item in tree)
            {
                parts.Add((string)item["_tpl"] + "@" + (string)item["slotId"]);
            }
            string first = (string)tree[0]["_tpl"];
            parts.RemoveAt(0);
            parts.Sort(string.CompareOrdinal);
            parts.Insert(0, first);

            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes("expansionstore-grid-" + string.Join("|", parts)));
                StringBuilder text = new StringBuilder();
                foreach (byte part in hash)
                {
                    text.Append(part.ToString("x2"));
                }
                return text.ToString().Substring(0, 24);
            }
        }

        private static async Task SaveIconAsync(Item item, GridCell cell)
        {
            Texture2D icon = await CardArtExporter.RenderIconAsync(item, cell.Width * PIXELS_PER_CELL, cell.Height * PIXELS_PER_CELL);
            try
            {
                File.WriteAllBytes(Path.Combine(GridFolder, cell.Image + ".png"), icon.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.Destroy(icon);
            }
        }
    }
}
