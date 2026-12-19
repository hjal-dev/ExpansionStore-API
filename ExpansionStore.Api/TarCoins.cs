using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;

namespace ExpansionStore.Api;

public class TarCoinResult
{
    public bool Ok { get; set; }

    public bool Repeated { get; set; }

    public long Balance { get; set; }

    public string Error { get; set; } = "";

    public string Message { get; set; } = "";
}

public class TarCoinChange
{
    public string ModId { get; set; } = "";

    public string ModName { get; set; } = "";

    public long Amount { get; set; }

    public string Reason { get; set; } = "";

    public string RequestId { get; set; } = "";
}

public class TarCoinEarnings(string id, string name, Func<PmcData, long> calculate)
{
    public string Id { get; } = id;

    public string Name { get; } = name;

    public Func<PmcData, long> Calculate { get; } = calculate;
}

public interface ITarCoinBank
{
    long GetBalance(MongoId sessionId);

    TarCoinResult Change(MongoId sessionId, TarCoinChange change);

    HashSet<string> GetSkippedTasks(PmcData pmc);
}
