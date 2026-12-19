# MOD_TITLE

A mod for the Expansion Store (SPT 4.1).

## Build

Set `SptFolder` in `Directory.Build.props` to an install with [Expansion Store](https://github.com/hjal-dev/ExpansionStore). Close the server, run `dotnet build -t:Install`, then start the server and open the store.

## Change it

- `StoreCards.cs`: your tabs and cards.
- `ModMetadata.cs`: your name, version and licence.
- `pictures`: your own pictures. A normal card is square, like 700 x 700.

Find item IDs in the **Items** workspace in Expansion Store Studio. See the [API guide](https://github.com/hjal-dev/ExpansionStore-API) for more examples.
