using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace ExampleClientUnlock.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class ScannerCards(StoreApi store) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string modFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        string pictures = Path.Combine(modFolder, "pictures");

        // Our own token. The client plugin uses one for every scan.
        store.AddToken(
            "example-scanner-charge",
            "Scanner charge",
            "One charge is one scan. Needs the Field scanner.",
            Path.Combine(pictures, "icon.png")
        );

        StoreAddon addon = new StoreAddon("example-scanner", "Field Scanner", "Example", "1.0.0");
        StoreTab tab = addon.AddTab("scanner", "Field Scanner");
        tab.Icon = Path.Combine(pictures, "icon.png");

        // UnlocksFeature grants ownership once without delivering items.
        StoreCard scanner = tab.AddCard("scanner", "Field scanner", 300);
        scanner.Picture = Path.Combine(pictures, "camo-grey.png");
        scanner.Description = "Unlocks the scanner key in raid and in the menu.";
        scanner.UnlocksFeature();

        StoreSection tokens = addon.AddToStoreTab(StoreTabs.Tokens, StorePosition.Bottom);
        StoreCard charges = tokens.AddCard("charges", "5 scanner charges", 50);
        charges.Picture = Path.Combine(pictures, "camo-sand.png");
        charges.Description = "Five charges for the Field scanner.";
        charges.AddToken("example-scanner-charge", 5);
        charges.RequireCard(scanner);

        store.Register(addon);
        return Task.CompletedTask;
    }
}
