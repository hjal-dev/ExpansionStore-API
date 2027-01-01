# Make your own Expansion Store tab

Use Studio to make tabs and offers. Use the C# API when you need custom rewards or purchase requirements.

[ExampleCamoStore](../Examples/ExampleCamoStore) includes a tab, three cards, a custom reward and a custom lock.

## With Expansion Store Studio (no code)

Start the server once so Studio can read the store and item data. See [Studio quick start](../README.md#studio-quick-start) for making a tab, checking it and installing it.

### Moving things

[Moving tabs and cards in Studio](../README.md#moving-tabs-and-cards).

### Cards in the store's own tabs

Use **+ Add** under **Store tabs** or drop an existing card onto the store tab. See [placement and shared offers](../README.md#cards-in-the-stores-own-tabs).

### Groups and outfits

Use **More > Outfit** for a group card plus separate top and bottom offers. See [groups, outfits and kits](../README.md#groups-outfits-and-kits).

### What an offer can give

| Button | Gives |
|---|---|
| + Paste ids | Everything you copied the id of: items, presets, builds, clothing and hideout styles |
| + Items | Any item. Weapons and armour include their parts |
| + Weapon or preset | A complete weapon or armour the game knows |
| + My saved build | A weapon or equipment build saved in one of your profiles |
| + Clothing, voice, head | For the PMC, kept for good |
| + Hideout style | Walls, floors, ceilings and range marks, kept for good |
| + Token | Task, upgrade, craft and prestige tokens |
| + Gift code | One of SPT's gift codes, once per profile |
| + Stash lines | A bigger stash |
| + Feature unlock | Nothing by itself. Your own client plugin or server mod checks if the user owns the card, and switches something on. See [Unlocking features in your own mod](../README.md#unlocking-features-in-your-own-mod) |
| + Trader unlock | A trader offer the user can buy for roubles, but only after buying this card |
| + Counts as another offer | The user also owns that offer afterwards |

Mods can add more buttons here. See "Custom rewards and locks".

The quick way: open **Items**, select what you want (Ctrl for several) and press Ctrl+C. Then select a card and press Ctrl+V. Pasting an item again raises its count. Ids from a text file or a chat work too.

### Sharing it

Use **Export** for a standalone ZIP or an `expansion-store` folder for a server mod. See [export and install paths](../README.md#sharing-an-add-on).

## User choices

Studio saves changes from **Add-ons** to `user/mods/ExpansionStore/addon-overrides.json`. Updates to the add-on leave those overrides in place.

```json
{
  "disabledAddons": ["example-camo-store"],
  "prices": { "bd544b29bbbe253e3402a96e": 50 }
}
```

## The files

```
addon.json      who made it, version
content.json    tabs, pages, cards, prices, text
grants.json     what each offer gives and its locks
images/         card pictures and icons
```

`content.json` and `grants.json` are explained in [Extensions-Guide.md](Extensions-Guide.md). `addon.json`:

| Field | Meaning |
|---|---|
| `schemaVersion` | `1`. The store skips add-ons made for a newer format |
| `id` | Short and unique: `a-z`, `0-9` and dashes. Don't change it after release |
| `name`, `author`, `version`, `description` | Shown in the app |
| `requiresStoreVersion` | The oldest Expansion Store version it works with |

The store reads add-ons from three places, in this order:

1. `ExpansionStore/store/extensions/<id>/` (where the app saves)
2. `ExpansionStore/addons/<id>/`
3. `<AnyMod>/expansion-store/`

Cards in the store's own tabs are in `content.json` under `placements`. Add-ons without it keep working as before:

```json
"placements": [
  { "tabId": "6a4a25c93f6f25450e4ace3f", "position": "top", "blocks": [ ] }
]
```

`position` is `top` or `bottom`. `blocks` look the same as on your own pages, and their positions count from the top of your group. The store skips tabs that aren't open for cards and offers that aren't yours, and says so in the log.

If two add-ons share an id, the first one is used. A broken add-on is skipped and the log says why. The rest of the store keeps working.

Offers are remembered by their id. Keep an offer's id when you change its price, text or contents, or users who bought it won't own it any more.

## A store in your own mod (C#)

A server mod can make its own tabs and cards, change prices while the server runs, and read, give and take TarCoins. Users then need the Expansion Store to use your mod.

The full API (limits, sales, codes, tokens, purchase events and more) is in the [readme](../README.md).

### Setting it up

For a new mod, start with the template: `dotnet new install ExpansionStore.Templates`, then `dotnet new expansionstore -n MyStore --spt "C:\SPT"`. To add the store to a mod you already have:

1. Reference `ExpansionStore.Api.dll` (in `user/mods/ExpansionStore/`) and **don't ship your own copy**.
2. Tell SPT that your mod needs the store, in your mod's metadata:

```csharp
public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; } = new Dictionary<string, SemanticVersioning.Range>
{
    { "com.hj.expansionstore.server", new("^1.0.0") }
};
```

Without the store, SPT then says: `requires: com.hj.expansionstore.server to be installed`. SPT starts without any mods in that case, so mention it on your mod page.

Using something that came after 1.0, like `AllowRandomSales()`? Ask for `{ "com.hj.expansionstore", new("^1.1.0") }` instead. The older id above works with every 1.x store, but always counts as 1.0.x.

### Tabs and cards

Register them while the server starts. Later is refused.

```csharp
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class MyStore(StoreApi store) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        StoreAddon addon = new StoreAddon("my-store", "My Store", "Your name", "1.0.0");
        StoreTab tab = addon.AddTab("main", "My Store");
        tab.Icon = iconFile;

        StoreCard card = tab.AddCard("medkit", "Two Salewas", 40);
        card.Picture = pictureFile;
        card.AddItem("544fb45d4bdc2dee738b4568", 2);

        addon.AddToStoreTab(StoreTabs.Hot, StorePosition.Top).ShowCard(card);
        store.Register(addon);
        return Task.CompletedTask;
    }
}
```

Keep add-on and offer IDs stable after release. Purchases are tied to those IDs.

### Prices and hiding, at any time

```csharp
store.SetPrice("my-store", "medkit", 30, 40);
store.ResetPrice("my-store", "medkit");
store.HideCard("my-store", "medkit");
store.ShowCard("my-store", "medkit");
```

The last number in `SetPrice` is the crossed-out old price. Changes aren't saved, so set them again when the server starts. A user's own price always wins.

### TarCoins

```csharp
long balance = store.GetTarCoins(sessionId);
TarCoinResult given = store.GiveTarCoins(sessionId, "my-store", 50, "Won a challenge", "challenge-12");
TarCoinResult taken = store.TakeTarCoins(sessionId, "my-store", 20, "Entry fee", "fee-12");
```

- The last text is the **request id**. The same id pays only once per user, also after a restart. Make it fit the reason, like `"bonus-2026-12-12"` for a daily bonus.
- Check `given.Ok`. If it's `false`, `Error` and `Message` say why. Taking more than the user has is refused with `insufficient_funds`.
- The user always sees a message, like "+50 TarCoins from My Store: Won a challenge". If the game isn't running, it shows the next time they're in the main menu.
- In a custom reward, use `offer.GiveTarCoins(50)` instead. The store refuses the other way while a purchase is running.

### Two things that stop SPT from loading your mod

SPT loads mods by folder name. If yours comes before `ExpansionStore`, SPT can say it "was built for a different version of SPT". To avoid that:

- Don't make a class that inherits from a store class.
- Don't `await` something that returns a store class, such as `Task<TarCoinResult>`. The store's own methods don't need `await`.

Full examples: `Examples/ExampleCodeStore` (tabs and cards) and `Examples/ExampleDailyStore` (daily bonus, daily price, and a card that pays TarCoins).

## Custom rewards and locks (C#)

Reference `ExpansionStore.Api.dll` (in the Expansion Store server mod folder) and **don't ship your own copy**. Ask for `StoreApi` in a class that loads with the server:

```csharp
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class MyStoreKinds(StoreApi store) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        RewardKind reward = new RewardKind("mymod.surprise", "Surprise", GiveSurprise);
        reward.Fields.Add(new StoreField("item", "Which item", FieldType.Item));
        store.AddReward(reward);
        return Task.CompletedTask;
    }
}
```

- Start the server once. The app then shows a **+ Surprise** button with your fields.
- Field types: `Text`, `Number`, `Toggle`, `Choice`, `Item`, `Trader`, `Quest`.
- Read the creator's values with `offer.GetText("item")`, `GetNumber` and `GetToggle`.
- `RewardKind.Check` runs before the user pays. Return a message to refuse the purchase, or `null` to allow it.
- `RequirementKind` works the same way: return `null` when the lock is open, otherwise what's missing, like `"task Debut"`. The card shows "Requires task Debut".
- Put your mod's name in front of the id (`mymod.surprise`). If two mods use the same id, the first one wins.
- If your mod is missing, offers that use it show as unavailable.

The full code is in `Examples/ExampleCamoStore/CamoStoreKinds.cs`.
