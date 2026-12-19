using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.Customization;
using EFT.Hideout;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public static partial class CardArtExporter
    {
        private static readonly Dictionary<string, string> HideoutStyleTypes = new Dictionary<string, string>
        {
            { "67373f170eca6e03ab0d5391", "floor" },
            { "67373f1e5a5ee73f2a081baf", "wall" },
            { "673b3f595bf6b605c90fcdc2", "ceiling" },
            { "67373f330eca6e03ab0d5394", "shootingRangeMark" },
        };

        public static Texture2D HideoutIcon(HideoutCustomizationItem style, int size)
        {
            HideoutCustomizationIcons icons = Resources.Load<HideoutCustomizationIcons>("UI/Hideout/HideoutCustomizationIcons");
            Sprite sprite = icons == null ? null : icons.GetSprite(style.Name);
            if (sprite == null || sprite.texture == null)
            {
                throw new InvalidOperationException("the game has no picture of this hideout style");
            }

            return CopySpriteToFit(sprite, size, size);
        }

        public static Texture2D HideoutPicture(HideoutCustomizationItem style, int width, int height, float scale)
        {
            Texture2D icon = HideoutIcon(style, Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(width, height) * scale)));
            Texture2D picture = new Texture2D(width, height, TextureFormat.ARGB32, false);
            picture.SetPixels32(new Color32[width * height]);
            picture.SetPixels((width - icon.width) / 2, (height - icon.height) / 2, icon.width, icon.height, icon.GetPixels());
            picture.Apply();
            UnityEngine.Object.Destroy(icon);
            return picture;
        }

        public static async Task<int> ExportHideoutStylesAsync(Action<string> progress)
        {
            if (_busy)
            {
                throw new InvalidOperationException("an export is already running");
            }

            if (!Singleton<CustomizationSolver>.Instantiated)
            {
                throw new InvalidOperationException("the game's customisation list isn't loaded yet, try again from the main menu");
            }

            HideoutCustomizationIcons icons = Resources.Load<HideoutCustomizationIcons>("UI/Hideout/HideoutCustomizationIcons");
            if (icons == null)
            {
                throw new InvalidOperationException("couldn't load the game's hideout style icons (UI/Hideout/HideoutCustomizationIcons)");
            }

            List<HideoutCustomizationItem> styles = new List<HideoutCustomizationItem>();
            foreach (HideoutCustomizationItem item in Singleton<CustomizationSolver>.Instance.HideoutCustomizationItems)
            {
                if (item.Parent != null && HideoutStyleTypes.ContainsKey(item.Parent))
                {
                    styles.Add(item);
                }
            }

            _busy = true;
            int exported = 0;
            try
            {
                CardShape[] shapes = new CardShape[] { CardShape.Square, CardShape.Wide };

                for (int i = 0; i < styles.Count; i++)
                {
                    HideoutCustomizationItem style = styles[i];
                    string type = HideoutStyleTypes[style.Parent];
                    progress?.Invoke("Exporting hideout style " + (i + 1) + " of " + styles.Count + "...");

                    Sprite sprite = icons.GetSprite(style.Name);
                    if (sprite == null || sprite.texture == null)
                    {
                        CardArtPlugin.Log.LogWarning("card art: no hideout icon for " + style.Name + " (" + style.Id + "), skipped");
                        continue;
                    }

                    string name;
                    try
                    {
                        name = style.NameLocalizationKey.Localized();
                    }
                    catch
                    {
                        name = style.Name;
                    }

                    foreach (CardShape shape in shapes)
                    {
                        IntVec2 cardSize = CardSize(shape);
                        RectInt area = IconArea(shape);

                        Texture2D card = DrawBackdrop(cardSize.X, cardSize.Y);
                        Texture2D icon = CopySpriteToFit(sprite, area.width, area.height);
                        try
                        {
                            PasteCentered(icon, card, area);
                            Save(
                                card.EncodeToPNG(),
                                name,
                                style.Id.ToString(),
                                shape,
                                cardSize,
                                "hideout style, type " + type + ", icon " + style.Name
                            );
                            exported++;
                        }
                        finally
                        {
                            UnityEngine.Object.Destroy(card);
                            UnityEngine.Object.Destroy(icon);
                        }

                        await Task.Yield();
                    }
                }
            }
            finally
            {
                _busy = false;
            }

            return exported;
        }
    }
}
