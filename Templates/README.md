# ExpansionStore.Templates

C# templates for [Expansion Store](https://github.com/hjal-dev/ExpansionStore). Use the .NET 10 SDK.

```
dotnet new install ExpansionStore.Templates
```

| Template | Makes |
|---|---|
| `expansionstore` | A server mod with a tab and a card |
| `expansionstore-plugin` | A server mod and a BepInEx plugin. Buying the card unlocks something in game |

```
dotnet new expansionstore -n MyStore --creator Me --spt "C:\SPT"
cd MyStore
dotnet build -t:Install
```

`--creator` is your name. `--spt` sets your SPT folder.
`-t:Install` puts the mod in that folder. Close the server and the game first.

[API guide and examples](https://github.com/hjal-dev/ExpansionStore-API).

Licence: MIT.
