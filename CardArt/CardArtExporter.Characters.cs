using System;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public static partial class CardArtExporter
    {
        private static RectInt CharacterArea(CardShape shape)
        {
            if (shape == CardShape.Wide)
            {
                return new RectInt(240, 30, 940, 640);
            }

            return new RectInt(60, 30, 580, 640);
        }

        public static int ExportCharacterCards(string name, string source)
        {
            if (_busy)
            {
                throw new InvalidOperationException("an export is already running");
            }

            int layer = LayerMask.NameToLayer("Weapon Preview");
            if (layer < 0)
            {
                throw new InvalidOperationException("the game has no 'Weapon Preview' layer");
            }

            Camera template = null;
            int fewestLayers = int.MaxValue;
            foreach (Camera candidate in Camera.allCameras)
            {
                if (candidate == null || (candidate.cullingMask & (1 << layer)) == 0)
                {
                    continue;
                }

                int layers = CountBits(candidate.cullingMask);
                if (layers < fewestLayers)
                {
                    fewestLayers = layers;
                    template = candidate;
                }
            }

            if (template == null)
            {
                throw new InvalidOperationException("no camera is drawing the character, open BUILDS and pick a loadout first");
            }

            _busy = true;
            Texture2D shot = null;
            Texture2D cutout = null;
            int written = 0;
            try
            {
                Texture2D overBlack = RenderLayerOver(template, layer, Color.black);
                Texture2D overWhite = RenderLayerOver(template, layer, Color.white);
                try
                {
                    shot = MatteFromBlackAndWhite(overBlack, overWhite);
                }
                finally
                {
                    UnityEngine.Object.Destroy(overBlack);
                    UnityEngine.Object.Destroy(overWhite);
                }

                cutout = TrimToContent(shot);
                if (cutout == null)
                {
                    throw new InvalidOperationException("the render came out empty. Is the character on screen?");
                }

                Sprite sprite = UnityEngine.Sprite.Create(cutout, new Rect(0f, 0f, cutout.width, cutout.height), new Vector2(0.5f, 0.5f));
                CardShape[] shapes = new CardShape[] { CardShape.Square, CardShape.Wide };
                foreach (CardShape shape in shapes)
                {
                    IntVec2 cardSize = CardSize(shape);
                    RectInt area = CharacterArea(shape);
                    Texture2D card = DrawBackdrop(cardSize.X, cardSize.Y);
                    Texture2D fitted = CopySpriteToFit(sprite, area.width, area.height);
                    try
                    {
                        PasteCentered(fitted, card, area);
                        Save(card.EncodeToPNG(), name, "character", shape, cardSize, source);
                        written++;
                    }
                    finally
                    {
                        UnityEngine.Object.Destroy(fitted);
                        UnityEngine.Object.Destroy(card);
                    }
                }

                UnityEngine.Object.Destroy(sprite);
            }
            finally
            {
                if (shot != null)
                {
                    UnityEngine.Object.Destroy(shot);
                }
                if (cutout != null)
                {
                    UnityEngine.Object.Destroy(cutout);
                }
                _busy = false;
            }

            return written;
        }

        private static Texture2D RenderLayerOver(Camera camera, int layer, Color background)
        {
            int width = Screen.width;
            int height = Screen.height;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);

            RenderTexture oldTarget = camera.targetTexture;
            CameraClearFlags oldClear = camera.clearFlags;
            Color oldBackground = camera.backgroundColor;
            int oldMask = camera.cullingMask;
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = background;
                camera.cullingMask = 1 << layer;
                camera.Render();

                RenderTexture.active = target;
                Texture2D shot = new Texture2D(width, height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                shot.Apply();
                return shot;
            }
            finally
            {
                camera.targetTexture = oldTarget;
                camera.clearFlags = oldClear;
                camera.backgroundColor = oldBackground;
                camera.cullingMask = oldMask;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private const float MatteFloor = 0.25f;

        public static Texture2D MatteFromBlackAndWhite(Texture2D overBlack, Texture2D overWhite)
        {
            Color32[] black = overBlack.GetPixels32();
            Color32[] white = overWhite.GetPixels32();
            Color32[] result = new Color32[black.Length];

            for (int i = 0; i < black.Length; i++)
            {
                float difference = ((white[i].r - black[i].r) + (white[i].g - black[i].g) + (white[i].b - black[i].b)) / (3f * 255f);
                float rawAlpha = Mathf.Clamp01(1f - difference);

                float alpha = Mathf.Clamp01((rawAlpha - MatteFloor) / (1f - MatteFloor));
                if (alpha <= 0f)
                {
                    result[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                alpha = Mathf.Max(alpha, 0.01f);
                float colourScale = 1f / Mathf.Max(rawAlpha, 0.01f);
                result[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(black[i].r * colourScale), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(black[i].g * colourScale), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(black[i].b * colourScale), 0, 255),
                    (byte)Mathf.RoundToInt(alpha * 255f)
                );
            }

            Texture2D matte = new Texture2D(overBlack.width, overBlack.height, TextureFormat.ARGB32, false);
            matte.SetPixels32(result);
            matte.Apply();
            return matte;
        }

        private static int CountBits(int mask)
        {
            int count = 0;
            for (int i = 0; i < 32; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
