using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Communications;
using Newtonsoft.Json;
using SPT.Common.Http;
using UnityEngine;

namespace ExamplePaidAction
{
    // Press F9 in a raid to heal fully for 50 TarCoins.
    [BepInPlugin("com.example.paidaction", "Example Paid Action", "1.0.0")]
    [BepInDependency("com.hj.expansionstore")]
    public class PaidHealPlugin : BaseUnityPlugin
    {
        private class HealResponse
        {
            [JsonProperty("ok")]
            public bool Ok { get; set; }

            [JsonProperty("error")]
            public string Error { get; set; } = "";
        }

        private ConfigEntry<KeyboardShortcut> _healKey;
        private Task<string> _request;
        private string _requestId;

        private void Awake()
        {
            _healKey = Config.Bind("Paid heal", "Heal key", new KeyboardShortcut(KeyCode.F9));
        }

        private void Update()
        {
            if (_request != null)
            {
                // Apply the heal on the main thread after payment succeeds.
                if (_request.IsCompleted)
                {
                    Finish();
                }
                return;
            }

            if (_healKey.Value.IsDown() && FindPlayer() != null)
            {
                Send();
            }
        }

        private static Player FindPlayer()
        {
            if (!Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance is HideoutGameWorld)
            {
                return null;
            }

            Player player = Singleton<GameWorld>.Instance.MainPlayer;
            if (player == null || player.ActiveHealthController == null || !player.ActiveHealthController.IsAlive)
            {
                return null;
            }

            return player;
        }

        private void Send()
        {
            // Reuse the request ID on retry to avoid a second charge.
            if (_requestId == null)
            {
                _requestId = Guid.NewGuid().ToString("N");
            }

            Dictionary<string, string> body = new Dictionary<string, string>();
            body["requestId"] = _requestId;
            string json = JsonConvert.SerializeObject(body);

            _request = Task.Run(() => RequestHandler.PostJsonAsync("/example/paidaction/heal", json));
        }

        private void Finish()
        {
            HealResponse response = null;
            try
            {
                response = JsonConvert.DeserializeObject<HealResponse>(_request.Result);
            }
            catch (Exception error)
            {
                Logger.LogWarning("the paid heal got no answer: " + error.Message);
            }

            _request = null;
            if (response == null)
            {
                NotificationManager.DisplayWarningNotification("The server didn't answer, press the key again");
                return;
            }

            _requestId = null;
            if (!response.Ok)
            {
                NotificationManager.DisplayWarningNotification(
                    response.Error == "insufficient_funds" ? "Not enough TarCoins" : "The heal didn't work"
                );
                return;
            }

            Player player = FindPlayer();
            if (player != null)
            {
                player.ActiveHealthController.RestoreFullHealth();
            }
        }
    }
}
