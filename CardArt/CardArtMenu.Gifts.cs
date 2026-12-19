using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BepInEx.Configuration;
using EFT.Communications;
using Newtonsoft.Json;
using SPT.Common.Http;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    public static partial class CardArtMenu
    {
        private static string _hideoutStatus = "";

        public static void DrawHideoutStyles(ConfigEntryBase entry)
        {
            GUILayout.BeginVertical();

            DrawExportButton("Export hideout styles", StartHideoutExport, true);
            DrawStatus(_hideoutStatus);

            GUILayout.EndVertical();
        }

        private static async void StartHideoutExport()
        {
            if (_running)
            {
                return;
            }

            _running = true;
            try
            {
                int exported = await CardArtExporter.ExportHideoutStylesAsync(
                    delegate(string text)
                    {
                        _hideoutStatus = text;
                    }
                );
                _hideoutStatus = exported + " hideout style images exported (Square + Wide each). See Open folder";
            }
            catch (Exception error)
            {
                _hideoutStatus = "Failed: " + error.Message;
                CardArtPlugin.Log.LogWarning("hideout style export failed: " + error);
            }
            finally
            {
                _running = false;
            }
        }

        private static string _giftStatus = "";

        private class GiftArtEntry
        {
            [JsonProperty("gift")]
            public string Gift { get; set; }

            [JsonProperty("templates")]
            public List<string> Templates { get; set; }
        }

        private class GiftArtResponse
        {
            [JsonProperty("ok")]
            public bool Ok { get; set; }

            [JsonProperty("gifts")]
            public List<GiftArtEntry> Gifts { get; set; }
        }

        public static void DrawGiftPacks(ConfigEntryBase entry)
        {
            GUILayout.BeginVertical();

            DrawExportButton("Export gift packs", StartGiftExport, true);
            DrawExportButton("Export gift item grid", StartGridExport, true);
            DrawStatus(_giftStatus);

            GUILayout.EndVertical();
        }

        private static async void StartGridExport()
        {
            if (_running)
            {
                return;
            }

            if (ExpansionStore.Store.StoreLauncher.InRaid)
            {
                _giftStatus = "Card art export only works in the menus";
                return;
            }

            _running = true;
            try
            {
                _giftStatus =
                    "Done: "
                    + await GridExporter.ExportGiftsAsync(
                        delegate(string text)
                        {
                            _giftStatus = text;
                        }
                    );
                NotificationManager.DisplayMessageNotification("Card art: gift item grid exported");
            }
            catch (Exception error)
            {
                _giftStatus = "Failed: " + error.Message;
                CardArtPlugin.Log.LogWarning("grid export failed: " + error);
            }
            finally
            {
                _running = false;
            }
        }

        private static Task ExportGift(GiftArtEntry gift, CardShape shape)
        {
            string source = "gift pack " + gift.Gift;
            return gift.Templates.Count >= 2
                ? CardArtExporter.ExportBundleAsync(gift.Templates, shape, source)
                : CardArtExporter.ExportTemplateAsync(gift.Templates[0], shape, source);
        }

        private static async void StartGiftExport()
        {
            if (_running)
            {
                return;
            }

            GiftArtResponse response;
            try
            {
                string json = RequestHandler.PostJson("/expansionstore/debug/giftart", "{}");
                response = JsonConvert.DeserializeObject<GiftArtResponse>(json);
            }
            catch (Exception error)
            {
                _giftStatus = "Couldn't ask the server: " + error.Message;
                return;
            }

            if (response == null || response.Gifts == null)
            {
                _giftStatus = "No answer. Is the server mod installed and up to date?";
                return;
            }

            _running = true;
            ExportCount count = new ExportCount();

            try
            {
                for (int i = 0; i < response.Gifts.Count; i++)
                {
                    GiftArtEntry gift = response.Gifts[i];
                    if (gift.Templates == null || gift.Templates.Count == 0)
                    {
                        continue;
                    }

                    _giftStatus = "Exporting gift pack " + (i + 1) + " of " + response.Gifts.Count + " (" + gift.Gift + ")...";
                    foreach (CardShape shape in SquareAndWide)
                    {
                        await count.Try(gift.Gift, shape, () => ExportGift(gift, shape));
                    }
                }
            }
            finally
            {
                _running = false;
            }

            _giftStatus = count.Exported + " gift pack images exported" + count.Summary;
        }
    }
}
