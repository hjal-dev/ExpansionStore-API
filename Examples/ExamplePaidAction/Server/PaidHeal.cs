using System.Text.Json.Serialization;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;

namespace ExamplePaidAction.Server;

public record HealRequest : IRequestData
{
    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = "";
}

public class HealResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("error")]
    public string Error { get; set; } = "";
}

// Keep the TarCoin price server-side.
[Injectable(InjectionType.Singleton)]
public class PaidHeal(StoreApi store, HttpResponseUtil http)
{
    // The source ID controls the label shown in the TarCoin notice.
    private const string ModId = "Paid Heal";
    private const int Price = 50;

    public ValueTask<string> Pay(MongoId sessionId, HealRequest request)
    {
        TarCoinResult taken = store.TakeTarCoins(sessionId, ModId, Price, "Full heal", request.RequestId);

        HealResponse response = new HealResponse();
        response.Ok = taken.Ok;
        response.Error = taken.Error;
        return new ValueTask<string>(http.NoBody(response));
    }
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class PaidHealRouter(JsonUtil jsonUtil, PaidHeal heal)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<HealRequest>("/example/paidaction/heal", async (url, info, sessionId, output, cancellationToken) =>
                await heal.Pay(sessionId, info)
            ),
        ]
    ) { }
