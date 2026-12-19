using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Enums.Hideout;

namespace ExampleApiBuilders;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class QuickCards(StoreApi store) : IOnLoad
{
    private const string M4Preset = "5af08cf886f774223c269184";
    private const string WoodlandTop = "5d1f623386f7744bcd135833";
    private const string Prapor = "54cb50c76803fa8b248b4571";
    private const string PbPistolOffer = "686e34616c2a18ed6b0eabfb";
    private const string M855 = "54527a984bdc2d4e668b4567";
    private const string BricksWall = "675467aa81067119a10938cb";
    private const string FactoryFloor = "675466a8215930ae4c03ac54";
    private const string WorkbenchCraft = "655b54e7065b076eb02c4b47";
    private const string DirtyCeiling = "675468d8c6e063d76309c60f";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string pictures = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "", "pictures");

        StoreAddon addon = new StoreAddon("example-quick-cards", "Quick Cards", "Example", "1.0.0");
        StoreTab tab = addon.AddTab("quick", "Quick Cards");
        tab.Icon = Path.Combine(pictures, "icon.png");

        // Tab names can be translated too. Players see the text for their game language, or English.
        tab.SetName("ru", "Быстрые карточки");
        tab.SetName("de", "Schnelle Karten");

        // A weapon preset. The card id is the preset id, and with no name the game's item name is used.
        StoreCard rifle = tab.AddPresetCard(M4Preset, 400);
        rifle.Picture = Path.Combine(pictures, "camo-wide.png");

        StoreCard top = tab.AddClothingCard(WoodlandTop, 150);
        top.Picture = Path.Combine(pictures, "camo-grey.png");

        List<string> styles = new List<string> { BricksWall, FactoryFloor, DirtyCeiling };
        StoreCard set = tab.AddHideoutSetCard("workshop-set", "Workshop set", 500, styles);
        set.Picture = Path.Combine(pictures, "camo-wide.png");

        // Every item for workbench level 1. It can be bought while level 1 is the next one to build.
        StoreCard upgrade = tab.AddUpgradeKitCard(HideoutAreas.Workbench, 1, 50);
        upgrade.Picture = Path.Combine(pictures, "camo-grey.png");

        // Everything for one hideout craft. The id is the recipe's id from hideout/production.json.
        StoreCard craft = tab.AddCraftKitCard(WorkbenchCraft, 50);
        craft.Picture = Path.Combine(pictures, "camo-sand.png");

        // An item that a trader sells. The card stays locked until the player has met that trader.
        StoreCard ammo = tab.AddTraderItemCard(Prapor, M855, 20, 60);
        ammo.Picture = Path.Combine(pictures, "camo-sand.png");

        ammo.SetName("ru", "Патроны M855 x60");
        ammo.SetDescription("ru", "60 патронов от Прапора.");
        ammo.SetName("de", "M855-Munition x60");

        // UnlockTraderOffer takes the trader ID and assort offer ID. UnlockTraderItem targets every offer for an item. Trader price, loyalty and stock still apply after unlocking.
        StoreCard pistol = tab.AddCard("pb-licence", "PB pistol licence", 150);
        pistol.Picture = Path.Combine(pictures, "camo-sand.png");
        pistol.UnlockTraderOffer(Prapor, PbPistolOffer, hideOnFlea: true);

        store.Register(addon);
        return Task.CompletedTask;
    }
}
