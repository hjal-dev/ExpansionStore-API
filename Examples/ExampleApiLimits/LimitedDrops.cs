using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace ExampleApiLimits;

// Purchase rules are rechecked server-side.
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class LimitedDrops(StoreApi store) : IOnLoad
{
    private const string M855 = "54527a984bdc2d4e668b4567";
    private const string M4Preset = "5af08cf886f774223c269184";
    private const string Salewa = "544fb45d4bdc2dee738b4568";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string pictures = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "", "pictures");

        StoreAddon addon = new StoreAddon("example-limited-drops", "Limited Drops", "Example", "1.0.0");
        StoreTab tab = addon.AddTab("drops", "Limited Drops");
        tab.Icon = Path.Combine(pictures, "icon.png");

        StoreCard daily = tab.AddCard("daily-ammo", "Daily ammo", 20);
        daily.Picture = Path.Combine(pictures, "camo-sand.png");
        daily.AddItem(M855, 60);
        daily.Cooldown(TimeSpan.FromHours(24));
        daily.LimitPerPlayer(5);

        // Stock is shared across profiles.
        StoreCard rare = tab.AddCard("rare-rifle", "Collector's M4A1", 900);
        rare.Picture = Path.Combine(pictures, "camo-wide.png");
        rare.Size = CardSize.Wide;
        rare.AddWeaponPreset(M4Preset);
        rare.GlobalStock(3);

        // Use UTC. AvailableUntil removes the card when the window closes.
        StoreCard weekend = tab.AddCard("weekend", "Weekend medkit", 25);
        weekend.Picture = Path.Combine(pictures, "camo-grey.png");
        weekend.AddItem(Salewa, 2);
        weekend.AvailableUntil(DateTime.UtcNow.AddDays(2));

        // AvailableFrom shows a locked card until the window opens.
        StoreCard soon = tab.AddCard("coming-soon", "Coming soon", 50);
        soon.Picture = Path.Combine(pictures, "camo-sand.png");
        soon.AddItem(Salewa, 5);
        soon.AvailableFrom(DateTime.UtcNow.AddHours(1));

        // PriceFor runs when the card is shown. Return -1 to use the base price.
        StoreCard veteran = tab.AddCard("veteran", "Veteran's ammo", 100);
        veteran.Picture = Path.Combine(pictures, "camo-sand.png");
        veteran.Description = "Half price from level 30.";
        veteran.AddItem(M855, 120);
        veteran.PriceFor = delegate(StorePlayer player)
        {
            return player.Level >= 30 ? 50 : -1;
        };

        store.Register(addon);
        return Task.CompletedTask;
    }
}
