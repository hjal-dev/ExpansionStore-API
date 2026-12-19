using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.Customization;
using EFT.InventoryLogic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public class StudioState
    {
        [JsonProperty("problem")]
        public string Problem = "";

        [JsonProperty("request")]
        public string Request = "";

        [JsonProperty("working")]
        public bool Working;

        [JsonProperty("done")]
        public int Done;

        [JsonProperty("total")]
        public int Total;

        [JsonProperty("port")]
        public int Port;

        [JsonProperty("token")]
        public string Token = "";

        [JsonProperty("failed")]
        public Dictionary<string, string> Failed = new Dictionary<string, string>();
    }

    public static class StudioRenderer
    {
        private const float SECONDS_BETWEEN_LOOKS = 1f;
        private const double PING_SECONDS = 10;
        private const int LONGEST_SIDE = 1024;

        private static readonly StudioState _state = new StudioState();
        private static float _nextLook;

        private static string StudioFolder
        {
            get { return Path.Combine(CardArtExporter.ExportFolder, "studio"); }
        }

        private static string RequestFile
        {
            get { return Path.Combine(StudioFolder, "request.json"); }
        }

        public static void Look()
        {
            if (Time.realtimeSinceStartup < _nextLook)
            {
                return;
            }
            _nextLook = Time.realtimeSinceStartup + SECONDS_BETWEEN_LOOKS;

            try
            {
                string ping = Path.Combine(StudioFolder, "ping");
                if (!File.Exists(ping) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(ping)).TotalSeconds > PING_SECONDS)
                {
                    StudioPose.Stop();
                    return;
                }

                _state.Problem = FindProblem();
                if (_state.Problem.Length == 0)
                {
                    StudioPose.Start();
                }
                _state.Port = StudioPose.Port;
                _state.Token = StudioPose.Token;
                WriteState();
                if (!_state.Working && _state.Problem.Length == 0 && File.Exists(RequestFile))
                {
                    Work(JObject.Parse(File.ReadAllText(RequestFile)));
                }
            }
            catch (Exception error)
            {
                CardArtPlugin.Log.LogWarning("card studio: " + error.Message);
            }
        }

        private static string FindProblem()
        {
            if (!CardArtPlugin.EnableCardArtExport.Value)
            {
                return "Card art export is switched off in the game's F12 menu.";
            }
            if (!Singleton<ItemFactory>.Instantiated || !Singleton<ItemIconCreator>.Instantiated)
            {
                return "The game is still loading. Wait for the main menu.";
            }
            if (InGameStatus.InRaid)
            {
                return "You're in a raid. Pictures are made in the menu.";
            }
            if (!_state.Working && (CardArtMenu.IsRunning || CardArtExporter.Busy))
            {
                return "The game is busy with another card art export.";
            }

            return "";
        }

        private static async void Work(JObject request)
        {
            JArray items = request["items"] as JArray ?? new JArray();
            _state.Request = (string)request["id"] ?? "";
            _state.Working = true;
            _state.Done = 0;
            _state.Total = items.Count;
            _state.Failed = new Dictionary<string, string>();
            bool ranInBackground = Application.runInBackground;
            Application.runInBackground = true;

            try
            {
                foreach (JToken entry in items)
                {
                    if (InGameStatus.InRaid || !IsCurrent(_state.Request))
                    {
                        break;
                    }

                    string id = (string)entry["id"];
                    try
                    {
                        await MakePictureAsync(id, entry, request);
                    }
                    catch (Exception error)
                    {
                        _state.Failed[id] = error.Message;
                        CardArtPlugin.Log.LogWarning("card studio: no picture of " + id + ": " + error);
                    }
                    _state.Done++;
                    WriteState();
                    await Task.Yield();
                }

                if (_state.Done == _state.Total && IsCurrent(_state.Request))
                {
                    File.Delete(RequestFile);
                }
                CardArtPlugin.Log.LogInfo(
                    "card studio: " + _state.Done + " of " + _state.Total + " done, " + _state.Failed.Count + " failed"
                );
            }
            catch (Exception error)
            {
                CardArtPlugin.Log.LogError("card studio stopped: " + error);
            }
            finally
            {
                Application.runInBackground = ranInBackground;
                _state.Working = false;
            }
        }

        private static bool IsCurrent(string id)
        {
            try
            {
                return File.Exists(RequestFile) && (string)JObject.Parse(File.ReadAllText(RequestFile))["id"] == id;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static async Task MakePictureAsync(string id, JToken entry, JObject request)
        {
            int width = (int?)request["width"] ?? 0;
            int height = (int?)request["height"] ?? 0;
            float scale = Mathf.Clamp((float?)request["scale"] ?? 1f, 0.02f, 4f);
            bool sized = width > 0 && height > 0;
            string name = (string)entry["name"] ?? id;
            Texture2D picture = null;
            try
            {
                if ((string)entry["kind"] == "hideout")
                {
                    HideoutCustomizationItem style = FindStyle(id);
                    picture = sized
                        ? CardArtExporter.HideoutPicture(style, width, height, Mathf.Min(1f, scale))
                        : CardArtExporter.HideoutIcon(style, LONGEST_SIDE);
                }
                else if (sized || StudioStage.IsDressed(entry) || StudioStage.UsesLighting(request["lighting"]))
                {
                    PoseView view = new PoseView();
                    view.Lighting = request["lighting"];
                    view.Show = (string)entry["show"] ?? "";
                    await StudioStage.OpenAsync(
                        entry,
                        delegate(StudioStage stage)
                        {
                            picture = sized ? stage.DrawScaled(view, width, height, scale) : stage.DrawFitted(view);
                            return Task.CompletedTask;
                        }
                    );
                }
                else
                {
                    Item item = BuildItem(entry);
                    IntVec2 cells = item.CalculateCellSize();
                    float size = (float)LONGEST_SIDE / Mathf.Max(1, Mathf.Max(cells.X, cells.Y));
                    picture = await CardArtExporter.RenderIconAsync(
                        item,
                        Mathf.Max(1, Mathf.RoundToInt(cells.X * size)),
                        Mathf.Max(1, Mathf.RoundToInt(cells.Y * size))
                    );
                }

                if (picture == null)
                {
                    throw new InvalidOperationException("The picture came out empty.");
                }
                SavePicture(picture, sized ? id + "-" + width + "x" + height : id, id, name);
            }
            finally
            {
                if (picture != null)
                {
                    UnityEngine.Object.Destroy(picture);
                }
            }
        }

        public static string SavePicture(Texture2D picture, string fileName, string id, string name)
        {
            string file = Path.Combine(StudioFolder, fileName + ".png");
            File.WriteAllBytes(file, picture.EncodeToPNG());
            File.WriteAllLines(
                Path.ChangeExtension(file, ".txt"),
                new string[]
                {
                    "item: " + name,
                    "templateId: " + id,
                    "shape: Item (" + picture.width + "x" + picture.height + ")",
                    "from: card studio",
                }
            );
            return file;
        }

        public static Item BuildItem(JToken entry)
        {
            JArray parts = entry["parts"] as JArray;
            if (parts == null || parts.Count == 0)
            {
                return Singleton<ItemFactory>.Instance.GetPresetItem((string)entry["id"]);
            }

            List<JObject> tree = new List<JObject>();
            foreach (JToken part in parts)
            {
                tree.Add((JObject)part);
            }
            return GridExporter.BuildItem(tree);
        }

        private static HideoutCustomizationItem FindStyle(string id)
        {
            if (Singleton<CustomizationSolver>.Instantiated)
            {
                foreach (HideoutCustomizationItem style in Singleton<CustomizationSolver>.Instance.HideoutCustomizationItems)
                {
                    if (style.Id.ToString() == id)
                    {
                        return style;
                    }
                }
            }

            throw new InvalidOperationException("the game doesn't know this hideout style");
        }

        private static void WriteState()
        {
            try
            {
                File.WriteAllText(Path.Combine(StudioFolder, "state.json"), JsonConvert.SerializeObject(_state));
            }
            catch (IOException)
            {
                _nextLook = 0f;
            }
        }
    }
}
