using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using BepInEx.Configuration;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public enum CardArtShapes
    {
        All,
        Square,
        Wide,
        Banner,
    }

    public static partial class CardArtMenu
    {
        private const float FIELD_WIDTH = 300f;
        private static string _idsText;
        private static string _status = "";
        private static bool _running;
        private static readonly CardShape[] SquareAndWide = new CardShape[] { CardShape.Square, CardShape.Wide };

        public static bool IsRunning
        {
            get { return _running; }
        }

        public static void Draw(ConfigEntryBase entry)
        {
            ConfigEntry<string> idsEntry = (ConfigEntry<string>)entry;
            if (_idsText == null)
            {
                _idsText = idsEntry.Value;
            }

            bool enabled = CardArtPlugin.EnableCardArtExport.Value;

            GUILayout.BeginVertical();

            _idsText = GUILayout.TextField(_idsText, GUILayout.Width(FIELD_WIDTH));

            GUILayout.BeginHorizontal();

            bool guiWasEnabled = GUI.enabled;
            GUI.enabled = guiWasEnabled && enabled && !_running;
            if (GUILayout.Button("Export card art", GUILayout.ExpandWidth(false)))
            {
                idsEntry.Value = _idsText;
                StartExport(ParseIds(_idsText));
            }
            GUI.enabled = guiWasEnabled;

            if (GUILayout.Button("Open folder", GUILayout.ExpandWidth(false)))
            {
                OpenExportFolder();
            }

            GUILayout.EndHorizontal();

            if (!enabled)
            {
                GUILayout.Label("Switch on 'Card art: enable export' first");
            }

            DrawStatus(_status);

            GUILayout.EndVertical();
        }

        private static void DrawExportButton(string label, Action start, bool ready)
        {
            bool guiWasEnabled = GUI.enabled;
            GUI.enabled = guiWasEnabled && CardArtPlugin.EnableCardArtExport.Value && !_running && ready;
            if (GUILayout.Button(label, GUILayout.ExpandWidth(false)))
            {
                start();
            }
            GUI.enabled = guiWasEnabled;
        }

        private static void DrawStatus(string status)
        {
            if (status.Length > 0)
            {
                GUILayout.Label(status);
            }
        }

        public static List<CardShape> ChosenShapes()
        {
            List<CardShape> shapes = new List<CardShape>();
            CardArtShapes choice = CardArtPlugin.CardArtShape.Value;

            if (choice == CardArtShapes.All || choice == CardArtShapes.Square)
            {
                shapes.Add(CardShape.Square);
            }
            if (choice == CardArtShapes.All || choice == CardArtShapes.Wide)
            {
                shapes.Add(CardShape.Wide);
            }
            if (choice == CardArtShapes.All || choice == CardArtShapes.Banner)
            {
                shapes.Add(CardShape.Banner);
            }

            return shapes;
        }

        private static bool _waitingForKey;

        public static bool IsWaitingForKey
        {
            get { return _waitingForKey; }
        }

        public static void DrawHotkey(ConfigEntryBase entry)
        {
            ConfigEntry<KeyboardShortcut> keyEntry = (ConfigEntry<KeyboardShortcut>)entry;

            GUILayout.BeginHorizontal();

            if (_waitingForKey)
            {
                GUILayout.Label("Press a key... (Esc cancels)");

                Event current = Event.current;
                if (
                    current != null
                    && current.type == EventType.KeyDown
                    && current.keyCode != KeyCode.None
                    && !IsModifierKey(current.keyCode)
                )
                {
                    if (current.keyCode != KeyCode.Escape)
                    {
                        List<KeyCode> modifiers = new List<KeyCode>();
                        if (current.control)
                        {
                            modifiers.Add(KeyCode.LeftControl);
                        }
                        if (current.shift)
                        {
                            modifiers.Add(KeyCode.LeftShift);
                        }
                        if (current.alt)
                        {
                            modifiers.Add(KeyCode.LeftAlt);
                        }

                        keyEntry.Value = new KeyboardShortcut(current.keyCode, modifiers.ToArray());
                    }

                    _waitingForKey = false;
                    current.Use();
                }
            }
            else
            {
                GUILayout.Label(keyEntry.Value.ToString(), GUILayout.ExpandWidth(false));

                if (GUILayout.Button("Change", GUILayout.ExpandWidth(false)))
                {
                    _waitingForKey = true;
                }

                if (GUILayout.Button("Reset", GUILayout.ExpandWidth(false)))
                {
                    keyEntry.Value = new KeyboardShortcut(KeyCode.UpArrow);
                }
            }

            GUILayout.EndHorizontal();
        }

        private static bool IsModifierKey(KeyCode key)
        {
            return key == KeyCode.LeftControl
                || key == KeyCode.RightControl
                || key == KeyCode.LeftShift
                || key == KeyCode.RightShift
                || key == KeyCode.LeftAlt
                || key == KeyCode.RightAlt
                || key == KeyCode.LeftCommand
                || key == KeyCode.RightCommand;
        }

        private static readonly CardArtShapes[] ShapeChoices = new CardArtShapes[]
        {
            CardArtShapes.All,
            CardArtShapes.Square,
            CardArtShapes.Wide,
            CardArtShapes.Banner,
        };

        public static void DrawShape(ConfigEntryBase entry)
        {
            ConfigEntry<CardArtShapes> shapeEntry = (ConfigEntry<CardArtShapes>)entry;

            GUILayout.BeginHorizontal();
            foreach (CardArtShapes choice in ShapeChoices)
            {
                string label = choice == shapeEntry.Value ? "[" + choice + "]" : choice.ToString();
                if (GUILayout.Button(label, GUILayout.ExpandWidth(false)))
                {
                    shapeEntry.Value = choice;
                }
            }
            GUILayout.EndHorizontal();
        }

        private static List<string> ParseIds(string text)
        {
            List<string> ids = new List<string>();
            string[] parts = text.Split(new char[] { ',', ' ', ';', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string part in parts)
            {
                string id = part.Trim();
                if (id.Length > 0 && !ids.Contains(id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        private static async void StartExport(List<string> ids)
        {
            if (_running)
            {
                return;
            }

            if (ids.Count == 0)
            {
                _status = "Type at least one template id";
                return;
            }

            bool bundle = CardArtPlugin.CardArtBundle.Value;
            if (bundle && (ids.Count < 2 || ids.Count > CardArtExporter.MAX_BUNDLE_ITEMS))
            {
                _status = "A bundle card needs 2 to " + CardArtExporter.MAX_BUNDLE_ITEMS + " ids (you have " + ids.Count + ")";
                return;
            }

            _running = true;
            List<CardShape> shapes = ChosenShapes();
            int total = bundle ? shapes.Count : ids.Count * shapes.Count;
            ExportCount count = new ExportCount();

            try
            {
                if (bundle)
                {
                    foreach (CardShape shape in shapes)
                    {
                        _status = "Exporting bundle " + count.Next + " of " + total + "...";

                        await count.Try("bundle", shape, () => CardArtExporter.ExportBundleAsync(ids, shape));
                    }
                }

                foreach (string id in (bundle ? new List<string>() : ids))
                {
                    foreach (CardShape shape in shapes)
                    {
                        _status = "Exporting " + count.Next + " of " + total + "...";

                        await count.Try(id, shape, () => CardArtExporter.ExportTemplateAsync(id, shape));
                    }
                }
            }
            finally
            {
                _running = false;
            }

            _status = count.Exported + " exported" + count.Summary;
        }

        public static void ExportHovered()
        {
            if (ExpansionStore.Store.StoreLauncher.InRaid)
            {
                NotificationManager.DisplayMessageNotification("Card art export only works in the menus");
                return;
            }

            if (_running || CardArtExporter.Busy)
            {
                NotificationManager.DisplayMessageNotification("Card art: an export is already running");
                return;
            }

            Item item = null;
            ItemUiContext ui = ItemUiContext.Instance;
            if (ui != null && ui.CurrentItemContext != null)
            {
                item = ui.CurrentItemContext.Item;
            }

            if (item == null && TryCaptureKitCharacter())
            {
                return;
            }

            if (item == null)
            {
                NotificationManager.DisplayMessageNotification("Card art: hover over an item first");
                return;
            }

            StartItemExport(item);
        }

        private static async void StartItemExport(Item item)
        {
            _running = true;
            string name = CardArtExporter.ItemName(item);
            int exported = 0;
            string lastError = "";

            try
            {
                foreach (CardShape shape in ChosenShapes())
                {
                    try
                    {
                        await CardArtExporter.ExportItemAsync(item, shape, "hovered item");
                        exported++;
                    }
                    catch (Exception error)
                    {
                        lastError = error.Message;
                        CardArtPlugin.Log.LogWarning(
                            "card art export failed for hovered " + item.TemplateId + " as " + shape + ": " + error
                        );
                    }
                }
            }
            finally
            {
                _running = false;
            }

            if (lastError.Length == 0)
            {
                _status = "Exported " + name + " (" + exported + " PNG)";
                NotificationManager.DisplayMessageNotification("Card art: exported " + name + " (" + exported + " PNG)");
            }
            else
            {
                _status = "Exported " + exported + " of " + name + ", failed: " + lastError;
                NotificationManager.DisplayWarningNotification("Card art: " + name + " failed: " + lastError);
            }
        }

        private static void OpenExportFolder()
        {
            try
            {
                Directory.CreateDirectory(CardArtExporter.ExportFolder);
                Process.Start("explorer.exe", "\"" + CardArtExporter.ExportFolder + "\"");
            }
            catch (Exception error)
            {
                _status = "Couldn't open the folder: " + error.Message;
            }
        }
    }
}
