using System;
using BepInEx.Configuration;

namespace ExpansionStore.CardArt
{
    internal sealed class ConfigurationManagerAttributes
    {
        public Action<ConfigEntryBase> CustomDrawer;
        public bool? HideDefaultButton;
        public bool? Browsable;

        public int? Order;
    }
}
