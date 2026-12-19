using System;
using System.Diagnostics;
using System.Threading.Tasks;
using EFT;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public static class StudioPose
    {
        private const int SMALLEST_LIVE = 64;
        private const int BIGGEST_LIVE = 1000;

        private static PoseServer _server;
        private static JObject _opening;
        private static JObject _showing;
        private static JObject _saving;
        private static bool _running;
        private static bool _closing;

        public static int Port
        {
            get { return _server == null ? 0 : _server.Port; }
        }

        public static string Token
        {
            get { return _server == null ? "" : _server.Token; }
        }

        public static void Start()
        {
            if (_server == null)
            {
                _server = new PoseServer();
            }
        }

        public static void Stop()
        {
            _closing = true;
            _opening = null;
            if (_server != null)
            {
                _server.Stop();
                _server = null;
            }
        }

        public static void Tick()
        {
            if (_server == null)
            {
                return;
            }

            string line;
            while (_server.TryTake(out line))
            {
                Read(line);
            }

            if (_opening != null && !_running)
            {
                JObject entry = _opening;
                _opening = null;
                Run(entry);
            }
        }

        private static void Read(string line)
        {
            if (line == PoseServer.GONE)
            {
                _closing = true;
                _opening = null;
                return;
            }

            try
            {
                JObject message = JObject.Parse(line);
                string type = (string)message["type"];
                if (type == "open")
                {
                    _closing = true;
                    _saving = null;
                    _opening = (JObject)message["item"];
                    _showing = message;
                }
                else if (type == "view")
                {
                    _showing = message;
                }
                else if (type == "save")
                {
                    _saving = message;
                }
            }
            catch (Exception error)
            {
                CardArtPlugin.Log.LogWarning("pose: couldn't read a message: " + error.Message);
            }
        }

        private static async void Run(JObject entry)
        {
            _running = true;
            _closing = false;
            bool ranInBackground = Application.runInBackground;
            Application.runInBackground = true;

            try
            {
                if (InGameStatus.InRaid)
                {
                    throw new InvalidOperationException("You're in a raid. Pictures are made in the menu.");
                }

                string id = (string)entry["id"];
                string name = (string)entry["name"] ?? id;
                await StudioStage.OpenAsync(
                    entry,
                    delegate(StudioStage stage)
                    {
                        return ShowAsync(stage, id, name);
                    }
                );
            }
            catch (Exception error)
            {
                CardArtPlugin.Log.LogWarning("pose failed: " + error);
                SendText("problem", error.Message);
            }
            finally
            {
                Application.runInBackground = ranInBackground;
                _running = false;
            }
        }

        private static void SendText(string key, string value)
        {
            if (_server != null)
            {
                JObject message = new JObject();
                message[key] = value;
                _server.SendText(message.ToString(Newtonsoft.Json.Formatting.None));
            }
        }

        private static async Task ShowAsync(StudioStage stage, string id, string name)
        {
            int frames = 0;
            long spent = 0;
            while (!_closing)
            {
                if (InGameStatus.InRaid)
                {
                    throw new InvalidOperationException("The raid started, so the model was closed.");
                }

                if (_showing != null)
                {
                    JObject message = _showing;
                    _showing = null;
                    int width = Mathf.Clamp((int?)message["width"] ?? 560, SMALLEST_LIVE, BIGGEST_LIVE);
                    int height = Mathf.Clamp((int?)message["height"] ?? 560, SMALLEST_LIVE, BIGGEST_LIVE);
                    Stopwatch watch = Stopwatch.StartNew();
                    PoseView view = PoseView.Read(message["view"]);
                    bool clean = (bool?)message["clean"] ?? false;
                    Texture2D frame = clean ? stage.DrawClean(view, width, height) : stage.DrawLive(view, width, height);
                    byte[] pixels = frame.GetRawTextureData();
                    UnityEngine.Object.Destroy(frame);
                    int milliseconds = (int)watch.ElapsedMilliseconds;
                    frames++;
                    spent += milliseconds;
                    if (_server != null)
                    {
                        _server.SendFrame(width, height, milliseconds, pixels);
                    }
                }

                if (_saving != null)
                {
                    JObject message = _saving;
                    _saving = null;
                    Save(stage, message, id, name);
                }

                await Task.Yield();
            }

            CardArtPlugin.Log.LogInfo("pose: " + name + ", " + frames + " frames, " + (frames == 0 ? 0 : spent / frames) + " ms each");
        }

        private static void Save(StudioStage stage, JObject message, string id, string name)
        {
            Texture2D picture = null;
            try
            {
                int width = (int?)message["width"] ?? 0;
                int height = (int?)message["height"] ?? 0;
                PoseView view = PoseView.Read(message["view"]);
                picture = width > 0 && height > 0 ? stage.DrawClean(view, width, height) : stage.DrawFitted(view);
                if (picture == null)
                {
                    SendText("notSaved", "The item is out of view, so there's nothing to save. Press Reset to find it.");
                    return;
                }

                string fileName = id + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                SendText("saved", StudioRenderer.SavePicture(picture, fileName, id, name));
            }
            catch (Exception error)
            {
                CardArtPlugin.Log.LogWarning("pose: no picture: " + error);
                SendText("notSaved", "Couldn't make the picture: " + error.Message);
            }
            finally
            {
                if (picture != null)
                {
                    UnityEngine.Object.Destroy(picture);
                }
            }
        }
    }
}
