# Expansion Store API and Studio

Integrate your mod with Expansion Store using the C# API, templates and examples. Use Studio for add-ons without code.

[Studio](#studio) · [C# API](#features) · [Examples](#examples)

API version: **3** (`StoreApi.Version`).

## Table of Contents

- [Studio](#studio)
  - [Install Studio](#install-studio)
  - [Studio quick start](#studio-quick-start)
  - [Sharing an add-on](#sharing-an-add-on)
  - [Card Art](#card-art)
- [Features](#features)
- [Installation](#installation)
- [Quick start](#quick-start)
- [What the API can do](#what-the-api-can-do)
  - [Tabs and cards](#tabs-and-cards)
  - [What a card gives](#what-a-card-gives)
  - [Trader unlocks](#trader-unlocks)
  - [Locks](#locks)
  - [Limits, cooldowns and stock](#limits-cooldowns-and-stock)
  - [Time windows](#time-windows)
  - [Prices while the server runs](#prices-while-the-server-runs)
  - [Price per user](#price-per-user)
  - [Sales](#sales)
  - [Discount codes](#discount-codes)
  - [After a purchase](#after-a-purchase)
  - [Who owns what](#who-owns-what)
  - [Free cards](#free-cards)
  - [Tokens](#tokens)
  - [Unlocking features in your own mod](#unlocking-features-in-your-own-mod)
  - [TarCoins](#tarcoins)
  - [Translations](#translations)
  - [Quick builders](#quick-builders)
  - [Add-ons made in Expansion Store Studio](#add-ons-made-in-expansion-store-studio)
  - [Custom rewards and locks](#custom-rewards-and-locks)
  - [Request ids](#request-ids)
- [Things that stop SPT from loading your mod](#things-that-stop-spt-from-loading-your-mod)
- [Examples](#examples)
- [Add-ons without code](#add-ons-without-code)
- [Build this repository](#build-this-repository)
- [Changes](#changes)
- [Licence](#licence)

## Studio

### Install Studio

Install [Expansion Store](https://github.com/hjal-dev/ExpansionStore) first. If the preview cannot start, check that Microsoft Edge WebView2 Runtime is installed.

1. Unzip `ExpansionStore-Studio-<version>.zip` into your SPT folder.
2. Start the SPT server once and let it finish. It writes the store and item data that Studio reads, including items from your mods.
3. Start `ExpansionStore.Studio.exe`. It finds the SPT folder by itself, or asks for it.

The game and the server can be closed while you use Studio. Keep the game open at the main menu for Pose and in-game pictures.

Studio uses GG Sans when available and falls back to the connected store’s font. To use your own GG Sans files, put them in a `fonts` folder next to `ExpansionStore.Studio.exe` and restart Studio. Choose a different font, accent, default export folder or shortcuts in **Settings**.

### Studio quick start

1. Name your tab, pick an icon, and choose where it shows: as a tab of its own, or under one of yours or the store's.
2. Add a card with **+ Card**.
3. Fill in **Look** (name, price, size, pictures), **Gives** (what the user gets) and **Locks** (who can buy it).
4. Press **Install**, then restart the SPT server.

- **Save** keeps an editable copy in `Documents\Expansion Store API`. Use **Open** to pick it up again.
- **Install** saves the project and copies it to `user/mods/ExpansionStore/store/extensions/<id>/` in the connected SPT folder. Restart SPT to load it. After editing a card, press **Install** again to update that copy.
- **Export** makes a package to share.
- **Check** lists issues. Double-click one to jump to it.

Open **Guide** in the sidebar for a walkthrough.

### Using Studio

In **Design**, pick a tab or card on the left and edit it in the inspector. Press **F11** to browse the store fullscreen, then **Esc** to return.

#### Pictures

Studio makes the product page and purchase confirmation pictures from your card picture. Use **Adjust card picture**, **Adjust product picture** and **Adjust purchase picture** to move and zoom them yourself. Under **More pictures** you can pick a different picture for the product page or the purchase confirmation, and add extra pictures that show as thumbnails on the product page. **Back to automatic** undoes your change to the purchase confirmation.

Open **Items**, pick a model and press **Pose**. Rotate it, adjust the lighting in the live preview, then make a picture or a spin. You can use a transparent background, the store background or your own image.

#### Moving tabs and cards

- **Cards:** drag them on the store page: onto an empty spot, next to another card, or onto a tab. You can also drag them in the list on the left.
- **Tabs:** drag yours in the list on the left. Drop one on the middle of another to make it a sub-tab. The store's own tabs can't be moved.
**Ctrl+Z** undoes edits. **Ctrl+Y** redoes them. Studio can recover an unsaved draft on startup.

#### Cards in the store's own tabs

Press **+ Add** next to **Store tabs**, or drop a card on a store tab. Your cards go at the top or the bottom of that page. A card you already made can show there as well, with its own size and picture. Its name, price and contents stay shared.

Open for cards: Hot, Themed Bundles, Full Outfits, Uppers, Lowers, Stash, Hideout, Voice and Special Offers. The store's own cards, names and icons can't be changed.

#### Groups, outfits and kits

A group card is a big card like the ones in Themed Bundles and Full Outfits. It shows how many things are inside and lists them on its product page. Users who buy it own the cards inside too, so they can't buy them twice.

Open **More > Outfit** to make a set: one group card for the outfit, plus a card for the top and one for the bottom, each with its own price. The single cards can go in the same tab, another tab of yours, or the store's Uppers and Lowers.

**More** also has card types for hideout styles, upgrades and crafts.

#### What a card can give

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
| + Feature unlock | Nothing by itself. Your own client plugin or server mod checks if the user owns the card, and switches something on. See "Unlocking features in your own mod" in the readme of the ExpansionStore-API repository |
| + Trader unlock | A trader offer the user can buy for roubles, but only after buying this card |
| + Counts as another offer | The user also owns that offer afterwards |

Server mods can [add reward types](README.md#custom-rewards-and-locks).

Copy IDs from **Items** with Ctrl+C, then paste onto a card with Ctrl+V. Pasting the same item again increases its quantity. Plain-text IDs work too.

#### New item mods

Installed a new item mod? Start the SPT server once, then press **SPT folder** to see its items.

#### Installed add-ons

Open **Add-ons**, then expand an add-on and its tab to edit prices. Clear a price to use the original again. Save changes and restart the server. These choices are saved in `user/mods/ExpansionStore/addon-overrides.json`, so updating the add-on doesn't undo them.

### Sharing an add-on

Use **Export** to package the add-on:

- **Stand-alone:** users extract it into their SPT folder. It lands in `user/mods/ExpansionStore/addons/<id>/`.
- **Inside your own mod:** an `expansion-store` folder to put next to your mod's DLL.

Don't make a mod folder that holds only data. SPT reports an error for every mod folder without a DLL.

Only share pictures you're allowed to share.

### Card Art

The Studio ZIP includes Card Art in `BepInEx/plugins/ExpansionStoreCardArt`.

Open F12 > Expansion Store Card Art:

| Setting | What it does |
|---|---|
| Enable export | Turns the buttons and the hotkey on |
| Shape | Square 700 x 700, Wide 1420 x 700, Banner 2100 x 510, or all three |
| Export hovered item | Hover an item in a menu and press **Up Arrow**. Doesn't work in raid |
| Export by id | Item ids with commas or spaces between them |
| One card for all ids | Puts 2 to 8 items on one picture |
| Hideout styles, gift packs, kits, weapon presets | A Square and a Wide picture of each |

Pictures are saved in `BepInEx/plugins/ExpansionStore/exports`.

## Features

- [Tabs and offers](#tabs-and-cards), including placements in existing store tabs.
- [Purchase rules](#limits-cooldowns-and-stock), [live pricing](#prices-while-the-server-runs) and [purchase events](#after-a-purchase).
- [TarCoins](#tarcoins), [tokens](#tokens) and [custom rewards and locks](#custom-rewards-and-locks).

## Installation

Users need [Expansion Store](https://github.com/hjal-dev/ExpansionStore) installed. It includes the API DLL.

### With a template

```
dotnet new install ExpansionStore.Templates
dotnet new expansionstore -n MyStore --creator Me --spt "C:\SPT"
cd MyStore
dotnet build -t:Install
```

Use `expansionstore-plugin` for a server mod with a client plugin. See [Templates](Templates/README.md).

### In a mod you already have

1. Reference `ExpansionStore.Api` from NuGet or the installed server mod. Leave the DLL out of your release.

   ```xml
   <PackageReference Include="ExpansionStore.Api" Version="1.1.0">
     <PrivateAssets>all</PrivateAssets>
     <ExcludeAssets>runtime</ExcludeAssets>
   </PackageReference>
   ```

2. SPT references: `SPTarkov.Server.Core`, `SPTarkov.DI`, `SPTarkov.Common` and `SemanticVersioning`.
3. Declare the runtime dependency:

   ```csharp
   public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; } = new Dictionary<string, SemanticVersioning.Range>
   {
       { "com.hj.expansionstore.server", new("^1.0.0") }
   };
   ```

   Declare Expansion Store on your mod page too. SPT skips mod loading if a required dependency is missing.

   Using something that came after 1.0, like `AllowRandomSales()`? Ask for `{ "com.hj.expansionstore", new("^1.1.0") }` instead. The older id above works with every 1.x store, but always counts as 1.0.x.

4. Inject `StoreApi` into a `PostLoad` service and register in `OnLoadAsync`.

## Quick start

Registers a tab and an offer, with a second placement at the top of Hot.

```csharp
using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace MyStore;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class MyStoreCards(StoreApi store) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string modFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        string pictures = Path.Combine(modFolder, "pictures");

        StoreAddon addon = new StoreAddon("my-store", "My Store", "Your name", "1.0.0");
        StoreTab tab = addon.AddTab("main", "My Store");
        tab.Icon = Path.Combine(pictures, "icon.png");

        StoreCard card = tab.AddCard("medkit", "Two Salewas", 40);
        card.Picture = Path.Combine(pictures, "card.png");
        card.AddItem("544fb45d4bdc2dee738b4568", 2);

        addon.AddToStoreTab(StoreTabs.Hot, StorePosition.Top).ShowCard(card);
        store.Register(addon);
        return Task.CompletedTask;
    }
}
```

Put `icon.png` and `card.png` in a `pictures` folder next to your DLL. Item ids are in Expansion Store Studio, under **Items**.

## What the API can do

### Tabs and cards

| Part | What it does |
|---|---|
| `new StoreAddon(id, name, author, version)` | One add-on per mod. The id uses `a-z`, `0-9` and `-`. |
| `addon.AddTab(id, name)` | A main tab. `tab.AddSubTab(id, name)` adds one under it. |
| `addon.AddSubTab(storeTabId, id, name)` | A sub-tab under one of the store's own tabs (`StoreTabs`, `StoreParentTabs`). |
| `addon.AddToStoreTab(StoreTabs.Hot, StorePosition.Top)` | Shows cards on one of the store's tabs. |
| `tab.AddCard(id, name, price)` | A card. `section.ShowCard(card)` shows the same card in another place. |
| `card.OldPrice`, `Tag`, `Size`, `Subtitle`, `Label`, `Description` | Looks. `CardTag` and `CardSize` hold the allowed values. |
| `card.Picture`, `ProductPicture`, `MorePictures` | Full file paths. PNG or JPG. |
| `card.PurchasePicture` | The picture in the purchase confirmation, 1420 x 700. Leave it empty to use the product page picture. |
| `card.MovingPicture` | Full path of a moving WebP or GIF, about 500 pixels and 3 seconds. It plays while the mouse is on the card. `card.Picture` is what it shows the rest of the time. |
| `card.MovingPictureRepeats` | `true`: it plays over and over while the card is on screen. |
| `card.ProductTint` | The dark fade over the product page picture: `ProductTint.Normal`, `Light` or `Off`. |
| `tab.Background` | A picture behind the tab's page (1920 x 1080 works best). Sub-tabs without their own use their main tab's. |
| `card.BuyOnce` | The card can be bought once per user. |

Register while the server starts; later is refused. **Don't change add-on or card ids after release**: a new id is a new card, and users who bought the old one don't own it.

### What a card gives

| Method | Gives |
|---|---|
| `AddItem(itemId, count)` | Items, by mail |
| `AddWeaponPreset(presetId)` / `AddBuild(items)` | One weapon (one per card) |
| `AddCustomization(id)` | Clothing, voice or hideout style |
| `AddToken(tokenId, count)` | Skip tokens or [your own tokens](#tokens) |
| `AddStashLines(lines)` | Stash rows |
| `AddGiftCode(code)` | One of SPT's gift codes |
| `AlsoOwns(card)` | Buying this card also counts as owning the other one |
| `AddReward(rewardId, values)` | A [custom reward](#custom-rewards-and-locks) |
| `UnlockTraderOffer(traderId, offerId)` / `UnlockTraderItem(traderId, itemId)` | A [trader offer](#trader-unlocks) the user can buy for RUB from then on |

### Trader unlocks

```csharp
StoreCard pistol = tab.AddCard("pb-licence", "PB pistol licence", 150);
pistol.UnlockTraderOffer("54cb50c76803fa8b248b4571", "686e34616c2a18ed6b0eabfb");
pistol.UnlockTraderItem("54cb50c76803fa8b248b4571", "59ff346386f77477562ff5e2", hideOnFlea: false);
```

- The trader offer is hidden from that trader until the user owns the card. After that it stays unlocked for good, and the user buys it at the trader like any other offer: the trader's price, loyalty level and stock.
- `UnlockTraderOffer` takes the offer id from the trader's `assort.json` (the same id WTT CommonLib and quest unlocks use). `UnlockTraderItem` takes an item id and unlocks every offer of that item at that trader.
- `hideOnFlea` (default `true`) also keeps it off the flea market until it's unlocked. It uses the game's own quest-lock flag.
- A card with an unlock is bought once. It shows "Unlocks at Prapor: ..." until the user owns it.
- Free cards from `GrantCard` unlock it too.
- If the trader doesn't sell that offer or item, the server log says so and nothing is hidden. Fence offers can't be unlocked.
- In Expansion Store Studio: **+ Trader unlock** under Rewards.

### Locks

`RequireLevel(level)`, `OnlyBelowLevel(level)`, `RequirePrestige(prestige)`, `RequireTrader(traderId, loyaltyLevel)`, `RequireCard(card)`, `AddLock(lockId, values)`.

A locked card shows what's missing, like "Requires level 30".

### Limits, cooldowns and stock

```csharp
card.LimitPerPlayer(5);
card.Cooldown(TimeSpan.FromHours(24));
card.GlobalStock(3);
```

- `LimitPerPlayer`: how many times one user can buy it. The card shows "2 of 5 left for you", then "Limit reached".
- `Cooldown`: time between two purchases by the same user. The card shows "Available again in 5 h".
- `GlobalStock`: how many exist on the whole server, for all users together. The card shows "3 left", then "Sold out". The count is saved in `data/store-global.json`.

The store checks the rules again when the user pays, so an old page can't get around them. Cards given with [`GrantCard`](#free-cards) don't use up stock.

### Time windows

```csharp
card.AvailableFrom(new DateTime(2026, 12, 24, 18, 0, 0, DateTimeKind.Utc));
card.AvailableUntil(DateTime.UtcNow.AddDays(2));
```

Before `AvailableFrom` the card is locked with a countdown ("Available in 1d 4h"). Until `AvailableUntil` it shows "Ends in ...", and after that it leaves the page. Use UTC times.

### Prices while the server runs

```csharp
store.SetPrice("my-store", "medkit", 30, 40);
store.ResetPrice("my-store", "medkit");
store.HideCard("my-store", "medkit");
store.ShowCard("my-store", "medkit");
```

The last `SetPrice` argument is the old price shown on the card. Reapply changes on startup. Studio overrides take precedence. Calls return `false` for unknown add-on or offer IDs.

### Price per user

```csharp
card.PriceFor = delegate(StorePlayer player)
{
    return player.Level >= 30 ? 50 : -1;
};
```

Return the price for this user, or `-1` for the normal price. `StorePlayer` has `SessionId`, `Profile`, `Level` and `Prestige`. It runs every time the card is shown, so keep it quick. An error in it is logged and the normal price is used.

### Sales

```csharp
store.StartSale("my-store", 25, TimeSpan.FromDays(3));
store.StartSale("my-store", 40, TimeSpan.FromHours(6), "ammo");
store.EndSale("my-store");
```

- Percent from 1 to 99, for a time. Pass a tab id to put one tab on sale.
- Cards show the old price crossed out. If several sales fit a card, the biggest one counts.
- A sale works on top of `SetPrice` and `PriceFor`, and isn't saved. `GetSales()` lists the running ones.
- TarCoin exchange offers never go on sale.

#### Random sales

The store puts a few random cards in its **Daily Deals** tab each day. Your cards only take part if you allow it:

```csharp
card.AllowRandomSales();
```

- Needs Expansion Store 1.1.0 or newer.
- The server owner picks how many cards and how big the sale is, 15 to 35% by default.
- Cards that cost less than 20 TarCoins, already have an old price, or sit in the Tokens tab are never picked.
- In Expansion Store Studio: **Allow random sales** under the price, or **Allow for all cards** on the tab.

### Discount codes

```csharp
store.AddCode("WELCOME10", 10);
store.AddCode("LAUNCH50", 50, 100, DateTime.UtcNow.AddDays(7));
store.RemoveCode("LAUNCH50");
```

- Users type codes into the **Discount Codes** tab. It only shows up while at least one code is active.
- A code takes its percent off the user's **next** purchase, after any sale.
- Each user can use a code once. `maxUses` counts all users together (`0` means no limit).
- Codes aren't case sensitive and can be up to 32 characters. Uses are saved in `data/store-global.json`.

### After a purchase

```csharp
store.OnPurchased += delegate(MongoId sessionId, StorePurchase purchase)
{
    if (purchase.AddonId == "my-store" && purchase.CardId == "coffee")
    {
        store.GiveTokens(sessionId, "my-store-stamp", 1, "stamp-" + purchase.RequestId);
    }
};
```

- It runs after every successful purchase from any add-on, once everything is saved. It also runs for [free cards](#free-cards), with `purchase.Free` set to `true`.
- `StorePurchase` has `OfferId`, `AddonId`, `CardId`, `Name`, `Price`, `Free`, `Reason` and `RequestId`. For the store's own cards `AddonId` is empty and `CardId` is the offer id.
- An error in your handler is logged. It doesn't undo the purchase.
- Inside the handler you can give tokens, TarCoins and free cards.

### Who owns what

```csharp
bool vip = store.Owns(sessionId, "my-store", "vip");
List<string> cards = store.GetOwnedCards(sessionId, "my-store");
```

A card counts as owned after one purchase, also when it can be bought again.

### Free cards

```csharp
CardResult result = store.GrantCard(sessionId, "my-store", "reward", "Loyalty reward", "reward-" + someId);
```

- The user gets the card as if they had bought it, for 0 TarCoins. Locks, limits and stock are skipped.
- Hidden cards can be given, so a reward card can stay off the page (`HideCard`).
- A card that can only be bought once can't be given twice.
- Not allowed during a purchase (`inside_purchase`), for example from a custom reward. Use `OnPurchased` instead.

### Tokens

```csharp
store.AddToken("my-store-stamp", "Loyalty stamp", "Three stamps get you a free AFAK.", iconFile);

int stamps = store.GetTokens(sessionId, "my-store-stamp");
CardResult given = store.GiveTokens(sessionId, "my-store-stamp", 1, "stamp-12");
CardResult used = store.UseToken(sessionId, "my-store-stamp", 3, "reward-12");
```

- Your tokens show on the store's Tokens page with their name, text, icon and how many the user has. Use a see-through PNG as the icon.
- Use the Tokens destination to sell a registered token directly on that page. [ExampleClientUnlock](Examples/ExampleClientUnlock) shows the server registration, offer placement and client spending in one example. In Studio, select **Tokens → + Token offer** and enter the same registered token ID.
- Put your mod's name in the token id. The store's own ids (`StoreToken`) can't be used.
- `UseToken` is refused with `not_enough_tokens` when the user has too few.
- `GetTokens(sessionId)` without an id returns all of the user's tokens.

**Prestige token**

The store has a Prestige token but doesn't sell it. Your mod can, with your own price and picture:

```csharp
StoreCard prestige = tab.AddCard("prestige", "Prestige token", 10000);
prestige.Description = "Use it in Character > Prestige. Resets level, tasks and hideout. You keep your stash.";
prestige.AddToken(StoreToken.Prestige);
```

The user goes up one prestige without meeting the unlock conditions, and the whole stash arrives in their messages. The **USE TOKEN** button only shows for users who have one.

### Unlocking features in your own mod

A card can unlock something in your own server mod or client plugin.

```csharp
StoreCard scanner = tab.AddCard("scanner", "Field scanner", 300);
scanner.UnlocksFeature();
```

`UnlocksFeature()` makes a card that gives no items and can be bought once. Use it for permanent unlocks, and your own [tokens](#tokens) for things that get used up.

**In a server mod:** ask `store.Owns(sessionId, "my-store", "scanner")`.

**In a BepInEx plugin:** reference `BepInEx/plugins/ExpansionStore/ExpansionStore.dll` (don't ship a copy) and add `[BepInDependency("com.hj.expansionstore")]`.

```csharp
if (ExpansionStoreClient.Owns("my-store", "scanner")) { }

int charges = ExpansionStoreClient.GetTokens("my-store-charge");
ExpansionStoreClient.UseToken("my-store-charge", 1, result =>
{
    if (result.Ok) { }
});

ExpansionStoreClient.CardUnlocked += (addonId, cardId) => { };
ExpansionStoreClient.Changed += () => { };
```

- `Owns` and `GetTokens` answer from memory, so they can run every frame. They say `false` and `0` until the main menu has loaded (`IsReady`).
- `CardUnlocked` runs when a card is bought or given while the game is open. `Changed` runs whenever cards or tokens change. Both run on the main thread.
- `UseToken` asks the server. Run your feature only when `result.Ok` is true. `result.Error` can be `not_enough_tokens`, `unknown_token`, `bad_request`, `server_error` or `no_answer`.
- The plugin can only use tokens added by mods, not the store's own.
- No C# needed for the card itself: in Expansion Store Studio, press **+ Feature unlock** on the **Gives** page. **Copy code line** copies the `Owns` line with the right ids.
- A user can edit a plugin, so check anything important on the server too.

### TarCoins

```csharp
long balance = store.GetTarCoins(sessionId);
TarCoinResult given = store.GiveTarCoins(sessionId, "my-store", 50, "Won a challenge", "challenge-12");
TarCoinResult taken = store.TakeTarCoins(sessionId, "my-store", 20, "Entry fee", "fee-12");
```

- Check `Ok`. If it's `false`, `Error` and `Message` say why. Taking more than the user has gives `insufficient_funds`.
- The user always gets a message, like "+50 TarCoins from My Store: Won a challenge".
- In a custom reward, use `offer.GiveTarCoins(50)` instead.

The TarCoin **item** is `StoreItems.TarCoin`, for putting one in loot or a reward. The store always adds it.

#### TarCoins a user has earned

For rewards that follow from the profile, like finished tasks, don't give coins one by one. Say how much the user has earned in total:

```csharp
store.AddEarnings("my-mod", "My Mod", pmc => CountFinishedTasks(pmc) * 100);
```

- Call it once, in `OnLoadAsync`. The store runs your function every time it needs the balance, so keep it quick.
- Return the total, not what is new. The store subtracts what was spent.
- Nothing is saved: if your mod is removed, its part of the balance goes too.
- TarCoin **items** in a task's rewards are left out by the store when the task was finished with a Task Skip token. You don't have to check that.
- In `AddEarnings`, leave out tasks finished with a Task Skip token yourself: `store.GetSkippedTasks(pmc)` has their ids. In a plugin, use `ExpansionStoreClient.IsTaskSkipped(taskId)`.
- [TarCoin Rewards](https://github.com/hjal-dev/TarCoin-Rewards) does this for achievements and tasks.
- `ExampleEarnings` is a small version of it.

### Translations

```csharp
tab.SetName("ru", "Быстрые карточки");
card.SetName("ru", "Патроны M855 x60");
card.SetSubtitle("de", "60 Schuss");
card.SetDescription("ru", "60 патронов от Прапора.");
```

Use the game's language codes (`en`, `ru`, `de`, `fr`, `es`, `ch` and so on). Users see their game's language, or English when there's no text for it.

### Quick builders

```csharp
tab.AddPresetCard("5af08cf886f774223c269184", 400);
tab.AddClothingCard("5d1f623386f7744bcd135833", 150);
tab.AddHideoutSetCard("workshop-set", "Workshop set", 500, styleIds);
tab.AddTraderItemCard(praporId, m855Id, 20, 60);
tab.AddUpgradeKitCard(HideoutAreas.Workbench, 1, 50);
tab.AddCraftKitCard(recipeId, 50);
```

| Builder | Card |
|---|---|
| `AddPresetCard(presetId, price, name = "")` | A wide card with the weapon preset. Card id = preset id. |
| `AddClothingCard(customizationId, price, name = "")` | Clothing, bought once. Card id = customization id. |
| `AddHideoutSetCard(id, name, price, styleIds)` | A banner card with several hideout styles, bought once. |
| `AddUpgradeKitCard(area, level, price, name = "")` | Every item for a hideout area level, found in raid. On sale while that level is the next one to build. Money isn't included. |
| `AddCraftKitCard(recipeId, price, name = "")` | Everything for one hideout craft, found in raid. Tools aren't included. The id is in `hideout/production.json`. |
| `AddTraderItemCard(traderId, itemId, price, count = 1, name = "")` | Items that unlock once the user has met that trader. Card id = `trader-item-count`. |

With no name, the card takes the game's name for the item, clothing or kit. On your own card, use `card.AddUpgradeKit(area, level)` or `card.AddCraftKit(recipeId)`. The builders return the card, so you can still set a picture, limits or anything else.

### Add-ons made in Expansion Store Studio

`SetPrice`, `ResetPrice`, `HideCard`, `ShowCard`, `StartSale`, `Owns`, `GetOwnedCards` and `GrantCard` also work on add-ons made in the app.

- The add-on id is the `id` in its `addon.json`.
- The card id is the offer id. The app shows it on each card under **Look**, with a **Copy card id** button.

Calls return `false` when that add-on isn't installed, so check the result.

### Custom rewards and locks

```csharp
RewardKind reward = new RewardKind("mymod.surprise", "Surprise", GiveSurprise);
reward.Fields.Add(new StoreField("item", "Which item", FieldType.Item));
store.AddReward(reward);
```

- After one server start, Expansion Store Studio shows a **+ Surprise** button with your fields.
- Field types: `Text`, `Number`, `Toggle`, `Choice`, `Item`, `Trader`, `Quest`. Read values with `offer.GetText`, `GetNumber` and `GetToggle`.
- `RewardKind.Check` runs before the user pays. Return a message to refuse, or `null` to allow.
- `RequirementKind` works the same way for locks: return `null` when open, or what's missing.

### Request ids

Giving and taking (TarCoins, tokens, free cards) needs a request id of up to 64 characters. The same id does nothing the second time, also after a restart. Make it fit the reason: `"bonus-2026-12-12"` for a daily bonus, or `"stamp-" + purchase.RequestId` for something tied to one purchase.

## Things that stop SPT from loading your mod

SPT loads mods by folder name. If yours comes before `ExpansionStore`, SPT can say it "was built for a different version of SPT". To avoid that:

- Don't make a class that inherits from a store class.
- Don't `await` anything that returns a store class. None of the store's methods need `await`.

## Examples

[Examples](Examples) are MIT licensed.

| Example | Shows |
|---|---|
| [`ExampleCodeStore`](Examples/ExampleCodeStore) | Tabs, sub-tabs, cards, locks, showing cards on Hot, setting up the dependency |
| [`ExampleDailyStore`](Examples/ExampleDailyStore) | A daily bonus, a daily price, a card that pays TarCoins |
| [`ExampleCamoStore`](Examples/ExampleCamoStore) | Custom rewards and locks for the app |
| [`ExampleApiEvents`](Examples/ExampleApiEvents) | `OnPurchased`, ownership, own tokens, free cards |
| [`ExampleApiLimits`](Examples/ExampleApiLimits) | Limits, cooldown, stock, time windows, price per user |
| [`ExampleApiSales`](Examples/ExampleApiSales) | Sales, discount codes, changing an app-made add-on |
| [`ExampleApiBuilders`](Examples/ExampleApiBuilders) | Quick builders and translations |
| [`ExampleClientUnlock`](Examples/ExampleClientUnlock) | Server and client example. The scanner unlocks in its own tab, and charges sold in Tokens are spent by the client plugin |
| [`ExampleEarnings`](Examples/ExampleEarnings) | Earning TarCoins from finished tasks (skipped ones pay nothing) and from surviving a raid |
| [`ExamplePaidAction`](Examples/ExamplePaidAction) | A plugin key that costs TarCoins: a full heal in raid |

## Add-ons without code

- [ADDON-GUIDE.md](docs/ADDON-GUIDE.md): make an add-on with Expansion Store Studio, and a first C# mod
- [Extensions-Guide.md](docs/Extensions-Guide.md): the files an add-on is made of

## Build this repository

| Folder | What's in it |
|---|---|
| `ExpansionStore.Api` | The API, on NuGet as `ExpansionStore.Api` |
| `Templates` | The templates, on NuGet as `ExpansionStore.Templates` |
| `Examples` | 10 example mods |
| `docs` | Guides for add-ons |

The game and SPT DLLs aren't in this repository. Copy them from your own SPT 4.1 install into a `References` folder here (server DLLs go in `References/Server`), or put this repository next to the Expansion Store one, which has the same folder.

`dotnet build ExpansionStore.Api` builds the API. `Build-Release.ps1` packs both NuGet packages. For Studio, run `dotnet build Studio`. `Build-Studio-Release.ps1` packages Studio and Card Art. The client half of `ExampleClientUnlock` needs the Expansion Store repository next to this one.

## Changes

- **3:** Purchase rules and events, trader unlocks, tokens and client API. Live prices and visibility also work on Studio add-ons.
- **2:** Live prices, card visibility and TarCoin operations.
- **1:** Tabs, offers, custom rewards and locks.

## Licence

The API, templates, examples, Studio and Card Art are [MIT licensed](LICENSE). Add-ons you make are yours.
