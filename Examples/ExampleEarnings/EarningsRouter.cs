using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Utils;

namespace ExampleEarnings;

// Award TarCoins after SPT saves the raid result.
[Injectable(TypePriority = OnLoadOrder.Routers + 1)]
public class EarningsRouter(JsonUtil jsonUtil, Earnings earnings)
    : StaticRouter(
        jsonUtil,
        [new RouteAction<EndLocalRaidRequestData>("/client/match/local/end", (url, info, sessionId, output, cancellationToken) =>
            {
                earnings.OnRaidEnded(sessionId, info);
                return new ValueTask<string>(output ?? "");
            })]
    ) { }
