using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Builds;
using HarmonyLib;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public static partial class CardArtMenu
    {
        private static FieldInfo _currentBuildField;

        private static bool TryCaptureKitCharacter()
        {
            EquipmentBuildsScreen screen = UnityEngine.Object.FindObjectOfType<EquipmentBuildsScreen>();
            if (screen == null || !screen.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (_currentBuildField == null)
            {
                _currentBuildField = AccessTools.Field(typeof(EquipmentBuildsScreen), "_currentBuild");
            }

            EquipmentBuild build = _currentBuildField != null ? _currentBuildField.GetValue(screen) as EquipmentBuild : null;
            if (build == null || !IsKitName(build.Name))
            {
                NotificationManager.DisplayMessageNotification(
                    "Card art: pick a kit (Starter - / Endgame - / Kit - ...) to capture its character"
                );
                return true;
            }

            try
            {
                int written = CardArtExporter.ExportCharacterCards(build.Name, "kit " + build.Id);
                NotificationManager.DisplayMessageNotification("Card art: captured " + build.Name + " (" + written + " PNG)");
            }
            catch (Exception error)
            {
                NotificationManager.DisplayMessageNotification("Card art: character capture failed: " + error.Message);
                CardArtPlugin.Log.LogWarning("character capture failed for " + build.Name + ": " + error);
            }

            return true;
        }

        private static string _weaponStatus = "";

        public static void DrawWeaponPresets(ConfigEntryBase entry)
        {
            GUILayout.BeginVertical();

            List<WeaponBuild> builds = SavedWeapons();
            HashSet<string> selected = SelectedWeaponIds();
            if (builds.Count == 0)
            {
                GUILayout.Label("No saved weapons. Save one in the MODDING screen");
            }

            foreach (WeaponBuild build in builds)
            {
                string id = build.Id.ToString();
                bool wasOn = selected.Contains(id);
                bool isOn = GUILayout.Toggle(wasOn, " " + PresetName(build) + "  (" + CardArtExporter.ItemName(build.Item) + ")");
                if (isOn != wasOn)
                {
                    if (isOn)
                    {
                        selected.Add(id);
                    }
                    else
                    {
                        selected.Remove(id);
                    }
                    CardArtPlugin.CardArtWeapons.Value = string.Join(",", selected);
                }
            }

            DrawExportButton("Export weapon presets", StartWeaponExport, selected.Count > 0);
            DrawStatus(_weaponStatus);

            GUILayout.EndVertical();
        }

        private static List<WeaponBuild> SavedWeapons()
        {
            List<WeaponBuild> builds = new List<WeaponBuild>();
            try
            {
                IEftSession session = Singleton<ClientApplication<IEftSession>>.Instance.GetClientBackEndSession();
                WeaponBuildsStorage storage = session != null ? session.WeaponBuildsStorage : null;
                if (storage == null || storage.WeaponBuilds == null)
                {
                    return builds;
                }

                foreach (WeaponBuild build in storage.WeaponBuilds.Values)
                {
                    if (build != null && build.Item != null && !build.FromPreset)
                    {
                        builds.Add(build);
                    }
                }
            }
            catch (Exception) { }

            return builds;
        }

        private static HashSet<string> SelectedWeaponIds()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (string part in (CardArtPlugin.CardArtWeapons.Value ?? "").Split(','))
            {
                if (part.Trim().Length > 0)
                {
                    ids.Add(part.Trim());
                }
            }

            return ids;
        }

        private static string PresetName(WeaponBuild build)
        {
            if (!string.IsNullOrEmpty(build.HandbookName))
            {
                return build.HandbookName;
            }

            return string.IsNullOrEmpty(build.ItemIconName) ? build.Id.ToString() : build.ItemIconName;
        }

        private static async void StartWeaponExport()
        {
            if (_running)
            {
                return;
            }

            HashSet<string> selected = SelectedWeaponIds();
            List<WeaponBuild> presets = new List<WeaponBuild>();
            foreach (WeaponBuild build in SavedWeapons())
            {
                if (selected.Contains(build.Id.ToString()))
                {
                    presets.Add(build);
                }
            }

            if (presets.Count == 0)
            {
                _weaponStatus = "Tick the weapons to export first";
                return;
            }

            _running = true;
            ExportCount count = new ExportCount();

            try
            {
                for (int i = 0; i < presets.Count; i++)
                {
                    WeaponBuild build = presets[i];
                    _weaponStatus = "Exporting preset " + (i + 1) + " of " + presets.Count + " (" + PresetName(build) + ")...";
                    foreach (CardShape shape in SquareAndWide)
                    {
                        await count.Try(PresetName(build), shape, () =>
                            CardArtExporter.ExportItemAsync(build.Item, shape, "preset " + build.Id)
                        );
                    }
                }
            }
            finally
            {
                _running = false;
            }

            _weaponStatus = count.Exported + " preset images exported for " + presets.Count + " presets" + count.Summary;
        }

        private static string _kitStatus = "";
        private static readonly string[] KitPrefixes = new string[] { "Starter - ", "Endgame - ", "Kit - " };

        private static readonly EquipmentSlot[] KitCardSlots = new EquipmentSlot[]
        {
            EquipmentSlot.FirstPrimaryWeapon,
            EquipmentSlot.Headwear,
            EquipmentSlot.ArmorVest,
            EquipmentSlot.TacticalVest,
            EquipmentSlot.Backpack,
            EquipmentSlot.SecondPrimaryWeapon,
        };

        public static void DrawKits(ConfigEntryBase entry)
        {
            GUILayout.BeginVertical();

            DrawExportButton("Export kits", StartKitExport, true);
            DrawStatus(_kitStatus);

            GUILayout.EndVertical();
        }

        private static bool IsKitName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            foreach (string prefix in KitPrefixes)
            {
                if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static List<Item> KitPieces(EquipmentBuild build)
        {
            List<Item> pieces = new List<Item>();
            bool hasMainWeapon = false;
            foreach (EquipmentSlot slotName in KitCardSlots)
            {
                Slot slot = build.Equipment.GetSlot(slotName);
                Item piece = slot != null ? slot.ContainedItem : null;
                if (piece == null)
                {
                    continue;
                }

                if (slotName == EquipmentSlot.FirstPrimaryWeapon)
                {
                    hasMainWeapon = true;
                }

                pieces.Add(piece);
            }

            if (!hasMainWeapon)
            {
                Slot holster = build.Equipment.GetSlot(EquipmentSlot.Holster);
                if (holster != null && holster.ContainedItem != null)
                {
                    pieces.Insert(0, holster.ContainedItem);
                }
            }

            return pieces;
        }

        private static Task ExportKit(EquipmentBuild build, List<Item> pieces, CardShape shape)
        {
            string source = "kit " + build.Id;
            return pieces.Count >= 2
                ? CardArtExporter.ExportItemsBundleAsync(pieces, shape, source)
                : CardArtExporter.ExportItemAsync(pieces[0], shape, source);
        }

        private static async void StartKitExport()
        {
            if (_running)
            {
                return;
            }

            List<EquipmentBuild> kits = new List<EquipmentBuild>();
            try
            {
                IEftSession session = Singleton<ClientApplication<IEftSession>>.Instance.GetClientBackEndSession();
                EquipmentBuildsStorage storage = session != null ? session.EquipmentBuildsStorage : null;
                if (storage == null || storage._equipmentBuilds == null)
                {
                    _kitStatus = "No saved loadouts found. Open the game's BUILDS screen once, then try again";
                    return;
                }

                foreach (EquipmentBuild build in storage._equipmentBuilds.Values)
                {
                    if (build != null && IsKitName(build.Name) && build.Equipment != null)
                    {
                        kits.Add(build);
                    }
                }
            }
            catch (Exception error)
            {
                _kitStatus = "Couldn't read the saved loadouts: " + error.Message;
                return;
            }

            if (kits.Count == 0)
            {
                _kitStatus = "No kits. Save a loadout in BUILDS named 'Starter - ...', 'Endgame - ...' or 'Kit - ...'";
                return;
            }

            _running = true;
            ExportCount count = new ExportCount();

            try
            {
                for (int i = 0; i < kits.Count; i++)
                {
                    EquipmentBuild build = kits[i];
                    _kitStatus = "Exporting kit " + (i + 1) + " of " + kits.Count + " (" + build.Name + ")...";

                    List<Item> pieces = KitPieces(build);
                    if (pieces.Count == 0)
                    {
                        count.Fail(build.Name, "nothing to draw");
                        continue;
                    }

                    foreach (CardShape shape in SquareAndWide)
                    {
                        await count.Try(build.Name, shape, () => ExportKit(build, pieces, shape));
                    }
                }
            }
            finally
            {
                _running = false;
            }

            _kitStatus = count.Exported + " kit images exported for " + kits.Count + " kits" + count.Summary;
        }
    }
}
