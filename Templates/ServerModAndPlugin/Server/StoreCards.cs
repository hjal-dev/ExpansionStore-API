using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace StoreModSpace;

// Register tabs and offers during PostLoad.
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class StoreCards(StoreApi store) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string modFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        string pictures = Path.Combine(modFolder, "pictures");

        // Keep offer IDs stable. Purchases are keyed by ID.
        StoreAddon addon = new StoreAddon("mod-dash-id", "MOD_TITLE", "AUTHOR_NAME", "1.0.0");
        StoreTab tab = addon.AddTab("main", "MOD_TITLE");
        tab.Icon = Path.Combine(pictures, "icon.png");

        // UnlocksFeature grants ownership without delivering items.
        StoreCard card = tab.AddCard("feature", "My feature", 300);
        card.Description = "Unlocks the F8 key.";
        card.Picture = Path.Combine(pictures, "card.png");
        card.UnlocksFeature();

        store.Register(addon);
        return Task.CompletedTask;
    }
}
