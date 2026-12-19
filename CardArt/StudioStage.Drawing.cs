using System;
using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;
using EFT.UI.WeaponModding;
using EFT.Visual;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public partial class StudioStage
    {
        public Texture2D DrawLive(PoseView view, int width, int height)
        {
            if (_body == null)
            {
                return DrawItem(view, width, height);
            }

            Texture2D picture = DrawPerson(view, width, height, LiveBackground);
            Color32[] pixels = picture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i].a = 255;
            }
            picture.SetPixels32(pixels);
            return picture;
        }

        public Texture2D DrawClean(PoseView view, int width, int height)
        {
            if (_body == null)
            {
                return DrawItem(view, width, height);
            }

            Texture2D black = null;
            Texture2D white = null;
            try
            {
                black = DrawPerson(view, width, height, Color.black);
                white = DrawPerson(view, width, height, Color.white);
                return CardArtExporter.MatteFromBlackAndWhite(black, white);
            }
            finally
            {
                UnityEngine.Object.Destroy(black);
                UnityEngine.Object.Destroy(white);
            }
        }

        public Texture2D DrawFitted(PoseView view)
        {
            Texture2D first = DrawClean(view, FITTED_SIZE, FITTED_SIZE);
            RectInt content = CardArtExporter.FindContent(first);
            UnityEngine.Object.Destroy(first);
            if (content.width == 0)
            {
                return null;
            }

            bool cut = content.xMin <= 0 || content.yMin <= 0 || content.xMax >= FITTED_SIZE || content.yMax >= FITTED_SIZE;
            PoseView filled = cut ? view : Fill(view, content, FITTED_SIZE, FITTED_SIZE, FITTED_FILL);
            Texture2D full = DrawClean(filled, FITTED_SIZE, FITTED_SIZE);
            Texture2D picture = CardArtExporter.TrimToContent(full);
            UnityEngine.Object.Destroy(full);
            return picture;
        }

        public Texture2D DrawScaled(PoseView view, int width, int height, float scale)
        {
            view = view.Copy();
            view.Zoom = 0.6f;
            int measureWidth = Mathf.Max(1, Mathf.RoundToInt((float)MEASURE_HEIGHT * width / height));
            Texture2D first = DrawClean(view, measureWidth, MEASURE_HEIGHT);
            RectInt content = CardArtExporter.FindContent(first);
            UnityEngine.Object.Destroy(first);
            if (content.width == 0)
            {
                return null;
            }

            return DrawClean(Fill(view, content, measureWidth, MEASURE_HEIGHT, scale), width, height);
        }

        private static PoseView Fill(PoseView view, RectInt content, int width, int height, float fill)
        {
            float grow = Mathf.Min(fill * width / content.width, fill * height / content.height);
            float half = height / 2f;
            PoseView filled = view.Copy();
            filled.Zoom = view.Zoom * grow;
            filled.X = (view.X - (content.center.x - width / 2f) / half) * grow;
            filled.Y = (view.Y - (content.center.y - half) / half) * grow;
            return filled;
        }

        private Texture2D DrawItem(PoseView view, int width, int height)
        {
            Camera camera = Camera;
            float near = camera.nearClipPlane;
            float far = camera.farClipPlane;
            IconCreatorBase<Item, ItemIcon>.IconRenderSettings settings = IconCreatorBase<Item, ItemIcon>.IconRenderSettings.Store();
            IconCreatorBase<Item, ItemIcon>.IconRenderSettings.Reset();
            _model.SetActive(true);
            try
            {
                _items.SetupScene(_model, new IntVec2(width, height), _pivot);
                camera.nearClipPlane = Mathf.Min(near, 0.01f);
                camera.farClipPlane = Mathf.Max(far, 5f);

                Vector3 center = WeaponPreview.GetBounds(_model).center;
                Transform transform = _model.transform;
                transform.RotateAround(center, Vector3.up, view.Yaw);
                transform.RotateAround(center, Vector3.right, view.Pitch);
                transform.RotateAround(center, Vector3.forward, view.Roll);
                camera.orthographicSize /= view.Zoom;
                transform.position += new Vector3(view.X, view.Y, 0f) * camera.orthographicSize;
                return Capture(camera, _items.light_0, view, width, height, new Color(0f, 0f, 0f, 0f));
            }
            finally
            {
                _model.SetActive(false);
                camera.nearClipPlane = near;
                camera.farClipPlane = far;
                settings.Restore();
            }
        }

        private Texture2D DrawPerson(PoseView view, int width, int height, Color background)
        {
            if (_show != view.Show)
            {
                _show = view.Show;
                ShowParts();
                Measure();
            }

            return DrawPersonNow(view, width, height, background);
        }

        private Texture2D DrawPersonNow(PoseView view, int width, int height, Color background)
        {
            Camera camera = Camera;
            IconShadow shadow = _people.iconShadow_0;
            bool hadShadow = shadow != null && shadow.enabled;
            IconCreatorBase<Item, ItemIcon>.IconRenderSettings settings = IconCreatorBase<Item, ItemIcon>.IconRenderSettings.Store();
            IconCreatorBase<Item, ItemIcon>.IconRenderSettings.Reset();
            try
            {
                if (shadow != null)
                {
                    shadow.enabled = false;
                }
                camera.renderingPath = _people._settings.RenderingPath;
                camera.orthographic = true;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = DISTANCE * 2f;
                camera.aspect = (float)width / height;
                camera.orthographicSize = Mathf.Max(_half.y, _half.x / camera.aspect) / view.Zoom;

                Quaternion turn =
                    Quaternion.AngleAxis(view.Roll, Vector3.forward)
                    * Quaternion.AngleAxis(view.Pitch, Vector3.right)
                    * Quaternion.AngleAxis(view.Yaw, Vector3.up)
                    * _people._settings.Rotation;
                Vector3 target = camera.transform.position + Vector3.forward * DISTANCE;
                target += new Vector3(view.X, view.Y, 0f) * camera.orthographicSize;
                _model.transform.rotation = turn;
                _model.transform.position = target - turn * _middle;
                return Capture(camera, _people.light_0, view, width, height, background);
            }
            finally
            {
                _model.transform.position = Waiting;
                if (shadow != null)
                {
                    shadow.enabled = hadShadow;
                }
                settings.Restore();
            }
        }

        private void ShowParts()
        {
            HashSet<Renderer> skins = new HashSet<Renderer>();
            foreach (KeyValuePair<EBodyModelPart, LoddedSkin> skin in _body.BodySkins)
            {
                bool wanted = _show == PoseView.GEAR || (_show == PoseView.PIECE && _piece.HasValue && skin.Key == _piece.Value);
                if (wanted && skin.Value != null)
                {
                    foreach (Renderer renderer in skin.Value.GetRenderers())
                    {
                        skins.Add(renderer);
                    }
                }
            }

            foreach (Renderer renderer in _visible)
            {
                if (renderer == null)
                {
                    continue;
                }
                if (_show == PoseView.PIECE && skins.Count > 0)
                {
                    renderer.enabled = skins.Contains(renderer);
                }
                else if (_show == PoseView.GEAR)
                {
                    renderer.enabled = !skins.Contains(renderer);
                }
                else
                {
                    renderer.enabled = true;
                }
            }
        }

        private void Measure()
        {
            _model.transform.rotation = _people._settings.Rotation;
            bool found = false;
            Bounds bounds = new Bounds();
            foreach (Renderer renderer in _visible)
            {
                if (
                    renderer == null
                    || !renderer.enabled
                    || !renderer.gameObject.activeInHierarchy
                    || renderer.bounds.extents == Vector3.zero
                )
                {
                    continue;
                }
                if (found)
                {
                    bounds.Encapsulate(renderer.bounds);
                }
                else
                {
                    bounds = renderer.bounds;
                    found = true;
                }
            }
            if (!found)
            {
                throw new InvalidOperationException("There's nothing to show. Try 'On your character' instead.");
            }

            Quaternion back = Quaternion.Inverse(_people._settings.Rotation);
            _middle = back * (bounds.center - _model.transform.position);
            float reach = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.y), 0.1f, 3f);
            _half = new Vector2(reach, reach);

            PoseView plain = new PoseView();
            plain.Show = _show;
            Texture2D black = DrawPersonNow(plain, MEASURE_HEIGHT, MEASURE_HEIGHT, Color.black);
            Texture2D white = DrawPersonNow(plain, MEASURE_HEIGHT, MEASURE_HEIGHT, Color.white);
            Texture2D clean = CardArtExporter.MatteFromBlackAndWhite(black, white);
            RectInt content = CardArtExporter.FindContent(clean);
            UnityEngine.Object.Destroy(black);
            UnityEngine.Object.Destroy(white);
            UnityEngine.Object.Destroy(clean);
            if (content.width == 0)
            {
                return;
            }

            float unit = reach * 2f / MEASURE_HEIGHT;
            Vector3 shift = new Vector3(content.center.x - MEASURE_HEIGHT / 2f, content.center.y - MEASURE_HEIGHT / 2f, 0f) * unit;
            _middle += back * shift;
            _half = new Vector2(content.width, content.height) * unit * 0.55f;
        }

        private Texture2D Capture(Camera camera, Light[] lights, PoseView view, int width, int height, Color background)
        {
            if (width < 1 || height < 1 || width > BIGGEST_SIDE || height > BIGGEST_SIDE)
            {
                throw new InvalidOperationException("That picture size isn't possible.");
            }

            int smooth = width * height <= SMOOTHEST_PIXELS ? 2 : 1;
            RenderTexture big = RenderTexture.GetTemporary(
                width * smooth,
                height * smooth,
                24,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default,
                8
            );
            RenderTexture small = RenderTexture.GetTemporary(width, height);
            RenderTexture active = RenderTexture.active;
            try
            {
                if (!big.IsCreated() && !big.Create())
                {
                    throw new InvalidOperationException("Your graphics card has no room for a picture this big. Pick a smaller size.");
                }

                camera.gameObject.SetActive(true);
                camera.targetTexture = big;
                camera.clearFlags = CameraClearFlags.Color;
                camera.backgroundColor = background;
                camera.useOcclusionCulling = false;
                IconShadow shadow = camera.GetComponent<IconShadow>();
                if (shadow != null)
                {
                    shadow.SetTexDimension(big.width, big.height);
                }
                RenderLit(camera, lights, view);
                Graphics.Blit(big, small);

                RenderTexture.active = small;
                Texture2D picture = new Texture2D(width, height, TextureFormat.ARGB32, false);
                picture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                picture.Apply();
                return picture;
            }
            finally
            {
                RenderTexture.active = active;
                camera.targetTexture = null;
                camera.gameObject.SetActive(false);
                RenderTexture.ReleaseTemporary(big);
                RenderTexture.ReleaseTemporary(small);
            }
        }
    }
}
