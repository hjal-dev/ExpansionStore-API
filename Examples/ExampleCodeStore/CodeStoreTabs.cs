using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace ExampleCodeStore;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class CodeStoreTabs(StoreApi store) : IOnLoad
{
    private const string M4Preset = "5af08cf886f774223c269184";
    private const string M855 = "54527a984bdc2d4e668b4567";
    private const string Salewa = "544fb45d4bdc2dee738b4568";
    private const string Prapor = "54cb50c76803fa8b248b4571";
    private const string WoodlandTop = "5d1f623386f7744bcd135833";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string modFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        string pictures = Path.Combine(modFolder, "pictures");

        StoreAddon addon = new StoreAddon("example-code-store", "Example Code Store", "Example", "1.0.0");
        addon.Description = "Tabs and cards made in C#.";

        StoreTab tab = addon.AddTab("main", "Code Store");
        tab.Icon = Path.Combine(pictures, "icon.png");

        StoreCard rifle = tab.AddCard("rifle", "M4A1 and ammo", 350);
        rifle.OldPrice = 500;
        rifle.Tag = CardTag.Sale;
        rifle.Size = CardSize.Wide;
        rifle.Subtitle = "Rifle and 60 rounds";
        rifle.Label = "Example";
        rifle.Description = "A complete M4A1 with 60 rounds of M855.";
        rifle.Picture = Path.Combine(pictures, "camo-wide.png");
        rifle.AddWeaponPreset(M4Preset);
        rifle.AddItem(M855, 60);

        StoreCard medkit = tab.AddCard("medkit", "Two Salewas", 40);
        medkit.Picture = Path.Combine(pictures, "camo-sand.png");
        medkit.AddItem(Salewa, 2);

        StoreTab clothes = tab.AddSubTab("clothes", "Clothes");
        StoreCard top = clothes.AddCard("top", "Woodland top", 200);
        top.Picture = Path.Combine(pictures, "camo-grey.png");
        top.BuyOnce = true;
        top.AddCustomization(WoodlandTop);

        StoreCard locked = tab.AddCard("locked", "Ammo for regulars", 10);
        locked.Picture = Path.Combine(pictures, "camo-sand.png");
        locked.AddItem(M855, 30);
        locked.RequireLevel(70);
        locked.RequireTrader(Prapor, 4);

        StoreSection hot = addon.AddToStoreTab(StoreTabs.Hot, StorePosition.Top);
        hot.ShowCard(rifle);
        hot.ShowCard(medkit);

        store.Register(addon);
        return Task.CompletedTask;
    }
}
