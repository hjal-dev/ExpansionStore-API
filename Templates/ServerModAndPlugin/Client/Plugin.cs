using BepInEx;
using BepInEx.Configuration;
using EFT.Communications;
using ExpansionStore;
using UnityEngine;

namespace StoreModSpace
{
    [BepInPlugin("com.authorplainid.modplainid", "MOD_TITLE", "1.0.0")]
    [BepInDependency("com.hj.expansionstore")]
    public class Plugin : BaseUnityPlugin
    {
        // Match the add-on and offer IDs in Server/StoreCards.cs.
        private const string AddonId = "mod-dash-id";
        private const string FeatureCard = "feature";

        private ConfigEntry<KeyboardShortcut> _featureKey;

        private void Awake()
        {
            _featureKey = Config.Bind("Feature", "Key", new KeyboardShortcut(KeyCode.F8));
        }

        private void Update()
        {
            if (!_featureKey.Value.IsDown())
            {
                return;
            }

            if (!ExpansionStoreClient.Owns(AddonId, FeatureCard))
            {
                NotificationManager.DisplayWarningNotification("Buy My feature in the Expansion Store");
                return;
            }

            NotificationManager.DisplayMessageNotification("My feature works");
        }
    }
}
