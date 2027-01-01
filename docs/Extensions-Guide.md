# Extension folders

File formats for hand-written add-ons. See the [add-on guide](ADDON-GUIDE.md) or [C# API](../README.md) for other ways to build one.

See [ExampleCamoStore](../Examples/ExampleCamoStore) for a complete example.

## The folder

```
store/extensions/<name>/
    content.json   tabs, pages, offers, prices and text
    grants.json    what each offer gives
    images/        card and tab pictures
```

- Folders load in name order, after the store's own catalog.
- Folders that start with `_` only load when `loadExampleExtension` is `true` in `config.json`.
- A folder that can't be read is skipped with an error in the server log. The rest of the store still works.
- Restart the server after a change.

## Ids

Every tab, page and offer needs its own id of 24 hex characters:

```powershell
-join ((1..24) | ForEach-Object { '{0:x}' -f (Get-Random -Maximum 16) })
```

If an id, text key or picture name is already taken, yours is skipped with a warning in the server log. Never change an offer's id later, because purchases are saved under it.

## content.json

Every list is optional.

| List | Notes |
|---|---|
| `menu[]` | One entry per tab. The store's own tabs use `order` 1 to 7, so use 100 or more to come after them. `parentId` makes it a sub-tab, one level deep. `iconUrl` and `selectedIconUrl` are the two icons |
| `pages[]` | `id` is the tab's `pageId`. `blocks[]` are the cards |
| `pages[].blocks[]` | `offerId`, `position {x,y}` on a grid of 4 columns, `aspectRatio` (like `"1:1"`, `"1:2"` or `"2:4"`), `images[]` for the card and `purchasePopupImage` for the product page. `countable` must match the grant |
| `offers[]` | The product page: `descriptionKey` and `countable` |
| `prices[]` | `id` is the offer id, `amountWithDiscount` is what the user pays. Without a price, or with 0, the card can't be bought |
| `locale` | `{ "en": { key: text } }`. Every key you use has to be in here. Other languages fall back to English |

`additionalSubtitleLabelKey` is the small badge on a card, like "Save 210 TC". `additionalSubtitleKey` is the text next to the subtitle. Leave that one empty on cards with requirements, because the store writes the reason for the lock there.

## grants.json

```json
{
  "version": 1,
  "offers": {
    "<offer id>": {
      "name": "Example Offer",
      "countable": true,
      "items": [
        { "tpl": "5449016a4bdc2d6f028b456f", "count": 1500000 }
      ],
      "requirements": {
        "level": 30,
        "prestige": 1,
        "traders": [ { "id": "54cb50c76803fa8b248b4571", "loyaltyLevel": 3 } ],
        "ownedOffers": [ "<another offer id>" ]
      }
    }
  }
}
```

| Field | What it does |
|---|---|
| `name` | Used in logs, the mail text and lock reasons |
| `countable` | `true` can be bought again and again, `false` only once |
| `items` | Sent by mail and kept for 365 days. Big counts are split into stacks |
| `itemTree` | A whole loadout with attachments: the `Items` of an equipment build, root first |
| `customizations` | Clothing, voices and hideout styles |
| `stashRows` | Extra stash rows |
| `coveredOffers` | Other offers the user also owns after this one |
| `gift` | A gift code from SPT's `configs/gifts.json`. Once per profile, also when it was redeemed in the chat |
| `requirements` | `level`, `maxLevel`, `prestige`, `traders` and `ownedOffers`, all optional. A locked card shows what's missing |
| `randomSale` | `true` lets the store pick this card for its Daily Deals and lower the price for a day |
| `exchange` | `true` counts the price towards the exchange limit in `config.json` |
| `problem` | Any text here makes the card unavailable, with the text as the reason |
| `custom`, `requirements.custom` | Rewards and locks from other mods: `[{ "kind": "mymod.surprise", "data": { "item": "..." } }]` |

A card is also unavailable when it gives an item or clothing that the server doesn't have.

## The exchange panel

A tab with the label `expansionstore:exchange` and no blocks shows the exchange panel. It reads `exchange.json` in the same folder. Each entry in `currencies[]` has `tpl`, `name`, `symbol`, `image`, `amountPerStep` and `tarCoinStep`, which is the TarCoin price of `amountPerStep`.

## Pictures

`images/<name>.png` or `.jpg` is served at `/files/shop/<name>.webp`. Use a new 24 character id as the name.

| Shape | Size | `aspectRatio` |
|---|---|---|
| Square | 700x700 | `"1:1"`, `"2:2"` |
| Wide | 1420x700 | `"1:2"`, `"2:4"` |
| Banner | 2100x510 | `"1:4"` |

`purchasePopupImage` should always be a Wide picture. The product page stretches it over the whole screen, so keep the item in the middle and away from the left and right edges.

### Making them in game

See [Card Art](../README.md#card-art) for export controls. Copy the exported images into your add-on's `images` folder.

## Weapon presets

Use **Card art: export weapon presets** in game to make the images. Pick the saved preset when building its card in Studio.

## Big tabs

Keep generated tab and offer IDs stable between runs.

## Add-ons

A folder with an `addon.json` is an add-on. Expansion Store Studio can open it, and users can switch it off or change its prices. See [ADDON-GUIDE.md](ADDON-GUIDE.md).
