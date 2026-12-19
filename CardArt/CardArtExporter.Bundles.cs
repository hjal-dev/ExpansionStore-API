using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public static partial class CardArtExporter
    {
        public static async Task<string> ExportBundleAsync(List<string> templateIds, CardShape shape, string source = null)
        {
            if (templateIds.Count < 2 || templateIds.Count > MAX_BUNDLE_ITEMS)
            {
                throw new InvalidOperationException("a bundle card needs 2 to " + MAX_BUNDLE_ITEMS + " ids, got " + templateIds.Count);
            }

            if (_busy)
            {
                throw new InvalidOperationException("an export is already running");
            }

            if (!Singleton<ItemFactory>.Instantiated || !Singleton<ItemIconCreator>.Instantiated)
            {
                throw new InvalidOperationException("the game isn't ready to render items yet, try again from the main menu");
            }

            List<Item> items = new List<Item>();
            foreach (string templateId in templateIds)
            {
                items.Add(Singleton<ItemFactory>.Instance.GetPresetItem(templateId));
            }

            return await ExportItemsBundleAsync(items, shape, source);
        }

        public static async Task<string> ExportItemsBundleAsync(List<Item> items, CardShape shape, string source = null)
        {
            if (items.Count < 2 || items.Count > MAX_BUNDLE_ITEMS)
            {
                throw new InvalidOperationException("a bundle card needs 2 to " + MAX_BUNDLE_ITEMS + " items, got " + items.Count);
            }

            if (_busy)
            {
                throw new InvalidOperationException("an export is already running");
            }

            if (!Singleton<ItemIconCreator>.Instantiated)
            {
                throw new InvalidOperationException("the game isn't ready to render items yet, try again from the main menu");
            }

            _busy = true;
            IntVec2 cardSize = CardSize(shape);
            Texture2D card = DrawBackdrop(cardSize.X, cardSize.Y);
            try
            {
                List<RectInt> slots = LayOutBundle(items, IconArea(shape), shape != CardShape.Banner);

                List<string> names = new List<string>();
                List<string> ids = new List<string>();
                for (int i = 0; i < items.Count; i++)
                {
                    await RenderIntoAsync(card, items[i], slots[i]);
                    names.Add(ItemName(items[i]));
                    ids.Add(items[i].TemplateId.ToString());
                }

                return Save(
                    card.EncodeToPNG(),
                    string.Join(" + ", names),
                    string.Join(", ", ids),
                    shape,
                    cardSize,
                    source ?? "bundle of " + items.Count
                );
            }
            finally
            {
                UnityEngine.Object.Destroy(card);
                _busy = false;
            }
        }

        public const int MAX_BUNDLE_ITEMS = 8;

        private const float MIN_SLOT_ASPECT = 0.6f;

        private const float MAX_SLOT_ASPECT = 3f;

        private const float BUNDLE_GAP = 0.04f;

        private const float TWO_ROWS_MIN_GAIN = 1.15f;

        private static List<RectInt> LayOutBundle(List<Item> items, RectInt area, bool allowTwoRows)
        {
            List<float> aspects = new List<float>();
            foreach (Item item in items)
            {
                IntVec2 cells = item.CalculateCellSize();
                float aspect = cells.Y > 0 ? (float)cells.X / cells.Y : 1f;
                aspects.Add(Mathf.Clamp(aspect, MIN_SLOT_ASPECT, MAX_SLOT_ASPECT));
            }

            float gap = area.width * BUNDLE_GAP;
            int count = aspects.Count;

            float oneRowHeight = RowHeight(aspects, 0, count, area.width, area.height, gap);

            int bestSplit = 0;
            float bestTwoRowHeight = 0f;
            if (allowTwoRows && count >= 3)
            {
                float rowAreaHeight = (area.height - gap) / 2f;
                for (int split = 1; split < count; split++)
                {
                    float top = RowHeight(aspects, 0, split, area.width, rowAreaHeight, gap);
                    float bottom = RowHeight(aspects, split, count, area.width, rowAreaHeight, gap);
                    float height = Mathf.Min(top, bottom);
                    if (height > bestTwoRowHeight)
                    {
                        bestTwoRowHeight = height;
                        bestSplit = split;
                    }
                }
            }

            List<RectInt> slots = new List<RectInt>();

            if (bestSplit > 0 && bestTwoRowHeight >= oneRowHeight * TWO_ROWS_MIN_GAIN)
            {
                float blockHeight = bestTwoRowHeight * 2f + gap;
                float bottomY = area.y + (area.height - blockHeight) / 2f;
                float topY = bottomY + bestTwoRowHeight + gap;

                PlaceRow(aspects, 0, bestSplit, area, bestTwoRowHeight, gap, topY, slots);
                PlaceRow(aspects, bestSplit, count, area, bestTwoRowHeight, gap, bottomY, slots);
                return slots;
            }

            float y = area.y + (area.height - oneRowHeight) / 2f;
            PlaceRow(aspects, 0, count, area, oneRowHeight, gap, y, slots);
            return slots;
        }

        private static float RowHeight(List<float> aspects, int from, int to, float width, float maxHeight, float gap)
        {
            float aspectSum = 0f;
            for (int i = from; i < to; i++)
            {
                aspectSum += aspects[i];
            }

            float availableWidth = width - gap * (to - from - 1);
            return Mathf.Min(maxHeight, availableWidth / aspectSum);
        }

        private static void PlaceRow(
            List<float> aspects,
            int from,
            int to,
            RectInt area,
            float height,
            float gap,
            float y,
            List<RectInt> slots
        )
        {
            float rowWidth = gap * (to - from - 1);
            for (int i = from; i < to; i++)
            {
                rowWidth += height * aspects[i];
            }

            float x = area.x + (area.width - rowWidth) / 2f;
            int slotHeight = Mathf.Max(1, Mathf.RoundToInt(height));

            for (int i = from; i < to; i++)
            {
                int slotWidth = Mathf.Max(1, Mathf.RoundToInt(height * aspects[i]));
                slots.Add(new RectInt(Mathf.RoundToInt(x), Mathf.RoundToInt(y), slotWidth, slotHeight));
                x += height * aspects[i] + gap;
            }
        }
    }
}
