# ExpansionStore.Api

C# API for adding offers, rewards and purchase rules to [Expansion Store](https://github.com/hjal-dev/ExpansionStore).

Reference the package at build time. Expansion Store supplies the DLL at runtime.

## Set up

1. Reference this package with `<PrivateAssets>all</PrivateAssets>` and `<ExcludeAssets>runtime</ExcludeAssets>`, so the store's own copy is used.
2. Reference SPT's server DLLs (`SPTarkov.Server.Core`, `SPTarkov.DI`, `SPTarkov.Common`) like any SPT server mod.
3. Add the store to your mod's dependencies: `{ "com.hj.expansionstore.server", new(">=1.0.0") }`.
4. Take `StoreApi` in an `[Injectable(TypePriority = OnLoadOrder.PostLoad)]` class and call `store.Register(addon)` in `OnLoadAsync`.

[API guide and examples](https://github.com/hjal-dev/ExpansionStore-API).

Licence: MIT.
