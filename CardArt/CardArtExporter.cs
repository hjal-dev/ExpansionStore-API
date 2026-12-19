using System;
using System.IO;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public enum CardShape
    {
        Square,
        Wide,
        Banner,
    }

    public static partial class CardArtExporter
    {
        private static bool _busy;

        public static bool Busy
        {
            get { return _busy; }
        }

        public static string ExportFolder
        {
            get { return Path.Combine(Path.GetDirectoryName(typeof(ExpansionStore.Plugin).Assembly.Location), "exports"); }
        }

        public static IntVec2 CardSize(CardShape shape)
        {
            if (shape == CardShape.Wide)
            {
                return new IntVec2(1420, 700);
            }

            if (shape == CardShape.Banner)
            {
                return new IntVec2(2100, 510);
            }

            return new IntVec2(700, 700);
        }

        private static RectInt IconArea(CardShape shape)
        {
            if (shape == CardShape.Wide)
            {
                return new RectInt(240, 160, 940, 470);
            }

            if (shape == CardShape.Banner)
            {
                return new RectInt(300, 120, 1500, 330);
            }

            return new RectInt(70, 150, 560, 480);
        }

        public static async Task<string> ExportTemplateAsync(string templateId, CardShape shape, string source = "template id")
        {
            if (!Singleton<ItemFactory>.Instantiated)
            {
                throw new InvalidOperationException("the game's item list isn't loaded yet, try again from the main menu");
            }

            Item item = Singleton<ItemFactory>.Instance.GetPresetItem(templateId);
            return await ExportItemAsync(item, shape, source);
        }

        public static async Task<string> ExportItemAsync(Item item, CardShape shape, string source)
        {
            if (_busy)
            {
                throw new InvalidOperationException("an export is already running");
            }

            if (!Singleton<ItemIconCreator>.Instantiated)
            {
                throw new InvalidOperationException("the game's icon renderer isn't ready yet, try again from the main menu");
            }

            _busy = true;
            IntVec2 cardSize = CardSize(shape);
            Texture2D card = DrawBackdrop(cardSize.X, cardSize.Y);
            try
            {
                await RenderIntoAsync(card, item, IconArea(shape));
                return Save(card.EncodeToPNG(), ItemName(item), item.TemplateId.ToString(), shape, cardSize, source);
            }
            finally
            {
                UnityEngine.Object.Destroy(card);
                _busy = false;
            }
        }

        public static string ItemName(Item item)
        {
            try
            {
                return item.Name.Localized();
            }
            catch
            {
                return item.Name;
            }
        }

        private static string Save(byte[] png, string name, string templateIds, CardShape shape, IntVec2 size, string source)
        {
            Directory.CreateDirectory(ExportFolder);

            string id = Guid.NewGuid().ToString("N").Substring(0, 24);
            string pngPath = Path.Combine(ExportFolder, id + ".png");
            File.WriteAllBytes(pngPath, png);

            string info =
                "item: "
                + name
                + Environment.NewLine
                + "templateId: "
                + templateIds
                + Environment.NewLine
                + "shape: "
                + shape
                + " ("
                + size.X
                + "x"
                + size.Y
                + ")"
                + Environment.NewLine
                + "from: "
                + source
                + Environment.NewLine
                + "exported: "
                + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                + Environment.NewLine;
            File.WriteAllText(Path.Combine(ExportFolder, id + ".txt"), info);

            CardArtPlugin.Log.LogInfo("card art: " + name + " (" + templateIds + ") as " + shape + " -> " + pngPath);
            return pngPath;
        }
    }
}
