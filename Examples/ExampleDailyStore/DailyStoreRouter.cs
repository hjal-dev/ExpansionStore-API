using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Utils;

namespace ExampleDailyStore;

[Injectable(TypePriority = OnLoadOrder.Routers + 1)]
public class DailyStoreRouter(JsonUtil jsonUtil, DailyStore dailyStore)
    : StaticRouter(jsonUtil, [new RouteAction<EmptyRequestData>("/client/game/start", (url, info, sessionId, output, cancellationToken) =>
            {
                dailyStore.OnGameStart(sessionId);
                return new ValueTask<string>(output ?? "");
            })]) { }
