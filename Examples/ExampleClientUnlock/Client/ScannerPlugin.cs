using BepInEx;
using BepInEx.Configuration;
using EFT.Communications;
using ExpansionStore;
using UnityEngine;

namespace ExampleClientUnlock
{
    [BepInPlugin("com.example.clientunlock", "Example Client Unlock", "1.0.0")]
    [BepInDependency("com.hj.expansionstore")]
    public class ScannerPlugin : BaseUnityPlugin
    {
        // Match the add-on and offer IDs registered on the server.
        private const string AddonId = "example-scanner";
        private const string ScannerCard = "scanner";
        private const string Charge = "example-scanner-charge";

        private ConfigEntry<KeyboardShortcut> _scanKey;
        private bool _scanning;

        private void Awake()
        {
            _scanKey = Config.Bind("Scanner", "Scan key", new KeyboardShortcut(KeyCode.F8));

            // CardUnlocked fires during the session.
            ExpansionStoreClient.CardUnlocked += OnCardUnlocked;
        }

        private void OnDestroy()
        {
            ExpansionStoreClient.CardUnlocked -= OnCardUnlocked;
        }

        private void OnCardUnlocked(string addonId, string cardId)
        {
            if (addonId == AddonId && cardId == ScannerCard)
            {
                NotificationManager.DisplayMessageNotification("Field scanner unlocked, press " + _scanKey.Value);
            }
        }

        private void Update()
        {
            if (!_scanKey.Value.IsDown() || _scanning)
            {
                return;
            }

            // Owns reads the client cache.
            if (!ExpansionStoreClient.Owns(AddonId, ScannerCard))
            {
                NotificationManager.DisplayWarningNotification("Buy the Field scanner in the Expansion Store");
                return;
            }

            // The server takes the token. The feature only runs once the server says yes.
            _scanning = true;
            ExpansionStoreClient.UseToken(Charge, 1, OnChargeUsed);
        }

        private void OnChargeUsed(TokenResult result)
        {
            _scanning = false;
            if (!result.Ok)
            {
                NotificationManager.DisplayWarningNotification(
                    result.Error == "not_enough_tokens" ? "No scanner charges left" : result.Message
                );
                return;
            }

            NotificationManager.DisplayMessageNotification("Scan done, " + ExpansionStoreClient.GetTokens(Charge) + " charges left");
        }
    }
}
