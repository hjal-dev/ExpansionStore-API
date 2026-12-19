using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.Customization;
using EFT.InventoryLogic;
using EFT.PlayerIcons;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public partial class StudioStage
    {
        private const string EMPTY_EQUIPMENT = "55d7217a4bdc2d86028b456d";
        private const int FITTED_SIZE = 1024;
        private const float FITTED_FILL = 0.96f;
        private const int MEASURE_HEIGHT = 360;
        private const int SMOOTHEST_PIXELS = 2100000;
        private const int BIGGEST_SIDE = 4096;
        private const int SETTLE_FRAMES = 12;
        private const float DISTANCE = 4f;

        private static readonly Color LiveBackground = new Color32(36, 38, 35, 255);
        private static readonly Vector3 Waiting = new Vector3(0f, -500f, 0f);

        private static PlayerIconCreator _people;

        private readonly GameObject _model;
        private readonly PreviewPivot _pivot;
        private readonly ItemIconCreator _items;
        private readonly PlayerBody _body;
        private readonly EBodyModelPart? _piece;
        private readonly List<Renderer> _visible = new List<Renderer>();
        private string _show = null;
        private Vector3 _middle;
        private Vector2 _half = Vector2.one;

        private StudioStage(ItemIconCreator items, GameObject model, PreviewPivot pivot)
        {
            _items = items;
            _model = model;
            _pivot = pivot;
        }

        private StudioStage(GameObject model, EBodyModelPart? piece)
        {
            _model = model;
            _piece = piece;
            _body = model.GetComponent<PlayerBody>();
        }

        private Camera Camera
        {
            get { return _body == null ? _items.camera_0 : _people.camera_0; }
        }

        public static bool IsDressed(JToken entry)
        {
            string kind = (string)entry["kind"];
            return kind == "suite" || kind == "head" || kind == "kit";
        }

        public static async Task OpenAsync(JToken entry, Func<StudioStage, Task> work)
        {
            bool opened = false;
            Exception problem = null;
            try
            {
                if (IsDressed(entry))
                {
                    EBodyModelPart? piece;
                    PlayerIconRequest request = MakeRequest(entry, out piece);
                    if (_people == null)
                    {
                        _people = new PlayerIconCreator();
                    }
                    await _people.RenderModel(
                        request,
                        async delegate(GameObject model, PreviewPivot pivot)
                        {
                            opened = true;
                            try
                            {
                                await _people.PrepareCameraAsync();
                                StudioStage stage = new StudioStage(model, piece);
                                await stage.SettleAsync();
                                await stage.WithLightingAsync(work);
                            }
                            catch (Exception error)
                            {
                                problem = error;
                            }
                            return null;
                        }
                    );
                }
                else
                {
                    ItemIconCreator items = Singleton<ItemIconCreator>.Instance;
                    await items.RenderModel(
                        StudioRenderer.BuildItem(entry),
                        async delegate(GameObject model, PreviewPivot pivot)
                        {
                            opened = true;
                            try
                            {
                                await items.PrepareCameraAsync();
                                await UseItemAsync(new StudioStage(items, model, pivot), work);
                            }
                            catch (Exception error)
                            {
                                problem = error;
                            }
                            return null;
                        }
                    );
                }
            }
            catch (Exception error)
            {
                if (!opened)
                {
                    ForgetPeople(entry);
                    throw;
                }
                CardArtPlugin.Log.LogInfo("card studio: closing the model gave: " + error.Message);
            }

            if (problem != null)
            {
                ExceptionDispatchInfo.Capture(problem).Throw();
            }
            if (!opened)
            {
                ForgetPeople(entry);
                throw new InvalidOperationException("The game couldn't load this one. The BepInEx log may say why.");
            }
        }

        private static void ForgetPeople(JToken entry)
        {
            if (!IsDressed(entry) || _people == null)
            {
                return;
            }

            if (_people.camera_0 != null)
            {
                UnityEngine.Object.Destroy(_people.camera_0.gameObject);
            }
            _people = null;
        }

        private static async Task UseItemAsync(StudioStage stage, Func<StudioStage, Task> work)
        {
            ShaderReplacer shaders = new ShaderReplacer();
            stage._model.SetActive(true);
            shaders.Replace(stage._model);
            stage._model.SetActive(false);
            try
            {
                await stage.WithLightingAsync(work);
            }
            finally
            {
                stage._model.SetActive(true);
                shaders.Restore();
                stage._model.SetActive(false);
            }
        }

        private static PlayerIconRequest MakeRequest(JToken entry, out EBodyModelPart? piece)
        {
            piece = null;
            IEftSession session = Singleton<ClientApplication<IEftSession>>.Instance.GetClientBackEndSession();
            if (session == null || session.Profile == null || session.Profile.Customization == null)
            {
                throw new InvalidOperationException("The game hasn't loaded your character yet. Wait for the main menu.");
            }

            BodyCustomization look = new BodyCustomization(session.Profile.Customization);
            string kind = (string)entry["kind"];
            InventoryEquipment equipment;
            if (kind == "kit")
            {
                equipment = StudioRenderer.BuildItem(entry) as InventoryEquipment;
            }
            else
            {
                MongoID id = new MongoID((string)entry["id"]);
                if (kind == "suite")
                {
                    CustomizationSuite suite = Singleton<CustomizationSolver>.Instance.GetSuite(id);
                    if (suite == null)
                    {
                        throw new InvalidOperationException("The game doesn't know this clothing.");
                    }
                    suite.SetClothingsToProfile(look);
                    piece = suite.MainBodyPart;
                }
                else
                {
                    look[EBodyModelPart.Head] = id;
                    piece = EBodyModelPart.Head;
                }
                equipment = MakeEmptyEquipment();
            }

            if (equipment == null)
            {
                throw new InvalidOperationException("The game couldn't read this kit.");
            }
            return new PlayerIconRequest(equipment, look);
        }

        private static InventoryEquipment MakeEmptyEquipment()
        {
            JObject root = new JObject();
            root["_id"] = new MongoID(true).ToString();
            root["_tpl"] = EMPTY_EQUIPMENT;
            List<JObject> tree = new List<JObject>();
            tree.Add(root);
            return GridExporter.BuildItem(tree) as InventoryEquipment;
        }

        private async Task SettleAsync()
        {
            _model.transform.position = Waiting;
            MenuPlayerPoser poser = _model.GetComponent<MenuPlayerPoser>();
            if (poser != null && poser.BottomShadow != null)
            {
                poser.BottomShadow.SetActive(false);
            }
            for (int i = 0; i < SETTLE_FRAMES; i++)
            {
                await Task.Yield();
            }

            foreach (Behaviour part in _model.GetComponentsInChildren<Behaviour>(true))
            {
                if (part != null && (part is MenuPlayerPoser || part.GetType().Name == "Animator"))
                {
                    part.enabled = false;
                }
            }
            foreach (Renderer renderer in _model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.enabled)
                {
                    _visible.Add(renderer);
                }
            }
        }
    }
}
