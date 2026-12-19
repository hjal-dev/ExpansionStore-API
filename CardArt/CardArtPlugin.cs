using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace ExpansionStore.CardArt
{
    [BepInPlugin("com.hj.expansionstore.cardart", "Expansion Store Card Art", "1.0.0")]
    [BepInDependency("com.hj.expansionstore")]
    public class CardArtPlugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;

        public static ConfigEntry<bool> EnableCardArtExport;
        public static ConfigEntry<CardArtShapes> CardArtShape;
        public static ConfigEntry<string> CardArtTemplateIds;
        public static ConfigEntry<KeyboardShortcut> CardArtHotkey;
        public static ConfigEntry<bool> CardArtBundle;
        public static ConfigEntry<string> CardArtHideoutStyles;
        public static ConfigEntry<string> CardArtGiftPacks;
        public static ConfigEntry<string> CardArtKits;
        public static ConfigEntry<string> CardArtWeapons;

        private const string CARD_ART_TEST_IDS =
            "544fb45d4bdc2dee738b4568, 5447a9cd4bdc2dbd208b4567, 5648a69d4bdc2ded0b8b457b, 545cdb794bdc2d3a198b456a, 5c0a840b86f7742ffa4f2482";

        private void Awake()
        {
            Log = Logger;
            SetupConfig();
        }

        private void Update()
        {
            StudioRenderer.Look();
            StudioPose.Tick();
            if (EnableCardArtExport.Value && !CardArtMenu.IsWaitingForKey && CardArtHotkey.Value.IsDown())
            {
                CardArtMenu.ExportHovered();
            }
        }

        private void SetupConfig()
        {
            ConfigurationManagerAttributes enableOrder = new ConfigurationManagerAttributes();
            enableOrder.Order = 30;
            EnableCardArtExport = Config.Bind(
                "Card art",
                "Card art: enable export",
                true,
                new ConfigDescription(
                    "Turns on the export buttons and the hotkey. Pictures are saved in BepInEx/plugins/ExpansionStore/exports.",
                    null,
                    enableOrder
                )
            );

            ConfigurationManagerAttributes shapeOrder = new ConfigurationManagerAttributes();
            shapeOrder.Order = 20;
            shapeOrder.CustomDrawer = CardArtMenu.DrawShape;
            shapeOrder.HideDefaultButton = true;
            CardArtShape = Config.Bind(
                "Card art",
                "Card art: shape",
                CardArtShapes.All,
                new ConfigDescription(
                    "The picture size: Square 700x700, Wide 1420x700, Banner 2100x510, or All for one of each.",
                    null,
                    shapeOrder
                )
            );

            ConfigurationManagerAttributes hotkeyOrder = new ConfigurationManagerAttributes();
            hotkeyOrder.Order = 15;
            hotkeyOrder.CustomDrawer = CardArtMenu.DrawHotkey;
            hotkeyOrder.HideDefaultButton = true;
            CardArtHotkey = Config.Bind(
                "Card art",
                "Card art: export hovered item",
                new KeyboardShortcut(KeyCode.UpArrow),
                new ConfigDescription(
                    "Hover an item in a menu and press this to export it. Weapons come out exactly as built. Doesn't work in raid.",
                    null,
                    hotkeyOrder
                )
            );

            ConfigurationManagerAttributes bundleOrder = new ConfigurationManagerAttributes();
            bundleOrder.Order = 12;
            CardArtBundle = Config.Bind(
                "Card art",
                "Card art: one card for all ids",
                false,
                new ConfigDescription(
                    "On: 'Export card art' puts every id below side by side on ONE card (a bundle or kit card), each item sized to its own shape with space between them. 2 to "
                        + CardArtExporter.MAX_BUNDLE_ITEMS
                        + " ids; best on Banner or Wide. Off: one card per id. The hotkey always exports just the hovered item.",
                    null,
                    bundleOrder
                )
            );

            ConfigurationManagerAttributes exportDrawer = new ConfigurationManagerAttributes();
            exportDrawer.CustomDrawer = CardArtMenu.Draw;
            exportDrawer.HideDefaultButton = true;
            exportDrawer.Order = 10;
            CardArtTemplateIds = Config.Bind(
                "Card art",
                "Card art: export by id",
                CARD_ART_TEST_IDS,
                new ConfigDescription(
                    "Item ids to export, separated by commas or spaces. Weapons come out as their default preset.",
                    null,
                    exportDrawer
                )
            );

            ConfigurationManagerAttributes hideoutDrawer = new ConfigurationManagerAttributes();
            hideoutDrawer.CustomDrawer = CardArtMenu.DrawHideoutStyles;
            hideoutDrawer.HideDefaultButton = true;
            hideoutDrawer.Order = 5;
            CardArtHideoutStyles = Config.Bind(
                "Card art",
                "Card art: export hideout styles",
                "",
                new ConfigDescription(
                    "Exports a Square and a Wide picture of every hideout wall, floor, ceiling and shooting range mark.",
                    null,
                    hideoutDrawer
                )
            );

            ConfigurationManagerAttributes giftDrawer = new ConfigurationManagerAttributes();
            giftDrawer.CustomDrawer = CardArtMenu.DrawGiftPacks;
            giftDrawer.HideDefaultButton = true;
            giftDrawer.Order = 4;
            CardArtGiftPacks = Config.Bind(
                "Card art",
                "Card art: export gift packs",
                "",
                new ConfigDescription(
                    "Exports a Square and a Wide picture for every SPT gift pack, showing its most valuable items. The server has to be running.",
                    null,
                    giftDrawer
                )
            );

            ConfigurationManagerAttributes kitDrawer = new ConfigurationManagerAttributes();
            kitDrawer.CustomDrawer = CardArtMenu.DrawKits;
            kitDrawer.HideDefaultButton = true;
            kitDrawer.Order = 3;
            CardArtKits = Config.Bind(
                "Card art",
                "Card art: export kits",
                "",
                new ConfigDescription(
                    "Exports a Square and a Wide picture for every loadout in BUILDS whose name starts with 'Starter - ', 'Endgame - ' or 'Kit - '.",
                    null,
                    kitDrawer
                )
            );

            ConfigurationManagerAttributes weaponDrawer = new ConfigurationManagerAttributes();
            weaponDrawer.CustomDrawer = CardArtMenu.DrawWeaponPresets;
            weaponDrawer.HideDefaultButton = true;
            weaponDrawer.Order = 2;
            CardArtWeapons = Config.Bind(
                "Card art",
                "Card art: export weapon presets",
                "",
                new ConfigDescription(
                    "Tick weapons you saved in the MODDING screen, then export a Square and a Wide picture of each.",
                    null,
                    weaponDrawer
                )
            );
        }
    }
}
