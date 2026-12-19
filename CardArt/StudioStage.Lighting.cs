using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public partial class StudioStage
    {
        public static bool UsesLighting(JToken lighting)
        {
            return lighting is JObject && (string)lighting["Preset"] != "Original";
        }

        private GameObject _rig;
        private Light _mainLight;
        private Light _fillLight;
        private Light _rimLight;

        private async Task WithLightingAsync(System.Func<StudioStage, Task> work)
        {
            try
            {
                await work(this);
            }
            finally
            {
                if (_rig != null)
                {
                    Object.Destroy(_rig);
                }
            }
        }

        private void RenderLit(Camera camera, Light[] existing, PoseView view)
        {
            JToken settings = view.Lighting;
            bool custom = UsesLighting(settings);
            bool[] enabled = new bool[existing.Length];
            for (int i = 0; i < existing.Length; i++)
            {
                enabled[i] = existing[i].enabled;
            }

            try
            {
                foreach (Light light in existing)
                {
                    light.enabled = !custom;
                }
                if (custom)
                {
                    if (_rig == null)
                    {
                        _rig = new GameObject("Card Art lighting");
                        _rig.SetActive(false);
                        _mainLight = CreateLight("Main");
                        _fillLight = CreateLight("Fill");
                        _rimLight = CreateLight("Rim");
                    }
                    _rig.transform.rotation = camera.transform.rotation;
                    float power = Mathf.Clamp((float?)settings["Brightness"] ?? 100f, 0f, 250f) / 100f;
                    float yaw = Mathf.Clamp((float?)settings["Horizontal"] ?? 25f, -90f, 90f);
                    float pitch = Mathf.Clamp((float?)settings["Vertical"] ?? 35f, -60f, 90f);
                    float fill = Mathf.Clamp((float?)settings["Fill"] ?? 60f, 0f, 150f) / 100f;
                    float rim = Mathf.Clamp((float?)settings["Rim"] ?? 40f, 0f, 150f) / 100f;
                    Color tint = Color.white;
                    if ((string)settings["Colour"] == "Warm")
                    {
                        tint = new Color(1f, 0.88f, 0.75f);
                    }
                    else if ((string)settings["Colour"] == "Cool")
                    {
                        tint = new Color(0.78f, 0.9f, 1f);
                    }

                    SetLight(_mainLight, camera, pitch, yaw, power, tint);
                    SetLight(_fillLight, camera, -10f, -yaw, power * fill, tint);
                    SetLight(_rimLight, camera, 20f, 155f, power * rim, tint);
                    _rig.SetActive(true);
                }
                camera.Render();
            }
            finally
            {
                if (_rig != null)
                {
                    _rig.SetActive(false);
                }
                for (int i = 0; i < existing.Length; i++)
                {
                    existing[i].enabled = enabled[i];
                }
            }
        }

        private Light CreateLight(string name)
        {
            GameObject source = new GameObject(name);
            source.transform.SetParent(_rig.transform, false);
            return source.AddComponent<Light>();
        }

        private static void SetLight(Light light, Camera camera, float pitch, float yaw, float power, Color tint)
        {
            light.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            light.type = LightType.Directional;
            light.cullingMask = camera.cullingMask;
            light.renderMode = LightRenderMode.ForcePixel;
            light.color = tint;
            light.intensity = power;
            light.shadows = LightShadows.None;
        }
    }
}
