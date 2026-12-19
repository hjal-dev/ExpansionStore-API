using System;
using System.Threading.Tasks;
using Comfort.Common;
using EFT.InventoryLogic;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public static partial class CardArtExporter
    {
        public static RectInt FindContent(Texture2D source)
        {
            Color32[] pixels = source.GetPixels32();
            int width = source.width;
            int height = source.height;
            int minX = width;
            int minY = height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a > 8)
                    {
                        if (x < minX)
                        {
                            minX = x;
                        }
                        if (x > maxX)
                        {
                            maxX = x;
                        }
                        if (y < minY)
                        {
                            minY = y;
                        }
                        if (y > maxY)
                        {
                            maxY = y;
                        }
                    }
                }
            }

            return maxX < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        public static Texture2D TrimToContent(Texture2D source)
        {
            RectInt content = FindContent(source);
            if (content.width == 0)
            {
                return null;
            }

            Texture2D cropped = new Texture2D(content.width, content.height, TextureFormat.ARGB32, false);
            cropped.SetPixels(source.GetPixels(content.x, content.y, content.width, content.height));
            cropped.Apply();
            return cropped;
        }

        public static async Task<Texture2D> RenderIconAsync(Item item, int width, int height)
        {
            Sprite sprite = await Singleton<ItemIconCreator>.Instance.GetItemSpriteAsync(item, new IntVec2(width, height));
            if (sprite == null)
            {
                throw new InvalidOperationException("EFT didn't render " + item.TemplateId);
            }

            bool ownsIcon;
            Texture2D icon = GetReadableIcon(sprite, width, height, out ownsIcon);
            if (ownsIcon)
            {
                Texture2D renderTexture = sprite.texture;
                UnityEngine.Object.Destroy(sprite);
                UnityEngine.Object.Destroy(renderTexture);
            }

            return icon;
        }

        private static async Task RenderIntoAsync(Texture2D card, Item item, RectInt rect)
        {
            Sprite sprite = await Singleton<ItemIconCreator>.Instance.GetItemSpriteAsync(item, new IntVec2(rect.width, rect.height));
            if (sprite == null)
            {
                throw new InvalidOperationException("EFT didn't render " + item.TemplateId);
            }

            bool ownsIcon;
            Texture2D icon = GetReadableIcon(sprite, rect.width, rect.height, out ownsIcon);
            PasteCentered(icon, card, rect);

            UnityEngine.Object.Destroy(icon);
            if (ownsIcon)
            {
                Texture2D renderTexture = sprite.texture;
                UnityEngine.Object.Destroy(sprite);
                UnityEngine.Object.Destroy(renderTexture);
            }
        }

        private static Texture2D GetReadableIcon(Sprite sprite, int width, int height, out bool ownsSprite)
        {
            Texture2D texture = sprite.texture;
            Rect rect = sprite.textureRect;

            ownsSprite = texture.isReadable && texture.name == "Icon";
            if (!ownsSprite)
            {
                CardArtPlugin.Log.LogInfo(
                    "card art: this item has a fixed icon ("
                        + texture.name
                        + ", "
                        + (int)rect.width
                        + "x"
                        + (int)rect.height
                        + "), scaling a copy of it to fit"
                );
            }

            return CopySpriteToFit(sprite, width, height);
        }

        private static Texture2D CopySpriteToFit(Sprite sprite, int width, int height)
        {
            Texture2D texture = sprite.texture;
            Rect rect = sprite.textureRect;

            float scale = Mathf.Min(width / rect.width, height / rect.height);
            int fittedWidth = Mathf.Max(1, Mathf.RoundToInt(rect.width * scale));
            int fittedHeight = Mathf.Max(1, Mathf.RoundToInt(rect.height * scale));

            RenderTexture temporary = RenderTexture.GetTemporary(fittedWidth, fittedHeight, 0, RenderTextureFormat.ARGB32);
            Vector2 uvScale = new Vector2(rect.width / texture.width, rect.height / texture.height);
            Vector2 uvOffset = new Vector2(rect.x / texture.width, rect.y / texture.height);
            Graphics.Blit(texture, temporary, uvScale, uvOffset);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = temporary;
            Texture2D copy = new Texture2D(fittedWidth, fittedHeight, TextureFormat.ARGB32, false);
            copy.ReadPixels(new Rect(0f, 0f, fittedWidth, fittedHeight), 0, 0, false);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);

            return copy;
        }

        private static Texture2D DrawBackdrop(int width, int height)
        {
            Color edge = new Color32(8, 11, 11, 255);
            Color middle = new Color32(38, 52, 50, 255);
            Color glow = new Color32(58, 74, 70, 255);

            Color32[] pixels = new Color32[width * height];
            System.Random noise = new System.Random(20260925);

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / (height - 1);

                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / (width - 1);

                    float dx = (u - 0.5f) / 0.75f;
                    float dy = (v - 0.55f) / 0.95f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance));
                    Color color = Color.Lerp(middle, edge, fade);

                    float gx = (u - 0.5f) / 0.45f;
                    float gy = (v - 0.25f) / 0.12f;
                    float glowAmount = 1f - Mathf.Clamp01(Mathf.Sqrt(gx * gx + gy * gy));
                    color = Color.Lerp(color, glow, glowAmount * glowAmount * 0.6f);

                    float grain = ((float)noise.NextDouble() - 0.5f) * (3f / 255f);
                    color.r = Mathf.Clamp01(color.r + grain);
                    color.g = Mathf.Clamp01(color.g + grain);
                    color.b = Mathf.Clamp01(color.b + grain);
                    color.a = 1f;

                    pixels[y * width + x] = color;
                }
            }

            Texture2D texture = new Texture2D(width, height, TextureFormat.ARGB32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static void PasteCentered(Texture2D icon, Texture2D card, RectInt area)
        {
            Color32[] iconPixels = icon.GetPixels32();
            Color32[] cardPixels = card.GetPixels32();

            int startX = area.x + (area.width - icon.width) / 2;
            int startY = area.y + (area.height - icon.height) / 2;

            for (int y = 0; y < icon.height; y++)
            {
                int cardY = startY + y;
                if (cardY < 0 || cardY >= card.height)
                {
                    continue;
                }

                for (int x = 0; x < icon.width; x++)
                {
                    int cardX = startX + x;
                    if (cardX < 0 || cardX >= card.width)
                    {
                        continue;
                    }

                    Color32 source = iconPixels[y * icon.width + x];
                    if (source.a == 0)
                    {
                        continue;
                    }

                    int index = cardY * card.width + cardX;
                    Color32 target = cardPixels[index];
                    float alpha = source.a / 255f;

                    target.r = (byte)Mathf.RoundToInt(source.r * alpha + target.r * (1f - alpha));
                    target.g = (byte)Mathf.RoundToInt(source.g * alpha + target.g * (1f - alpha));
                    target.b = (byte)Mathf.RoundToInt(source.b * alpha + target.b * (1f - alpha));
                    target.a = 255;
                    cardPixels[index] = target;
                }
            }

            card.SetPixels32(cardPixels);
            card.Apply();
        }
    }
}
