using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Enums;

namespace ExampleEarnings;

// Use AddEarnings for totals derived from the profile and GiveTarCoins for one-off events.
[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public class Earnings(StoreApi store) : IOnLoad
{
    private const string ModId = "example-earnings";
    private const int PerTask = 10;
    private const int PerSurvivedRaid = 15;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        // Keep the earnings callback cheap. It runs on balance reads.
        store.AddEarnings(ModId, "Example Earnings", CountTasks);
        return Task.CompletedTask;
    }

    // Return lifetime earnings. The store subtracts spending.
    private long CountTasks(PmcData pmc)
    {
        if (pmc.Quests == null)
        {
            return 0;
        }

        // Tasks finished with a Task Skip token pay nothing.
        HashSet<string> skipped = store.GetSkippedTasks(pmc);

        long total = 0;
        foreach (QuestStatus task in pmc.Quests)
        {
            if (task.Status == QuestStatusEnum.Success && !skipped.Contains(task.QId.ToString()))
            {
                total += PerTask;
            }
        }

        return total;
    }

    public void OnRaidEnded(MongoId sessionId, EndLocalRaidRequestData raid)
    {
        if (raid.Results == null || raid.Results.Result != ExitStatus.SURVIVED)
        {
            return;
        }

        // Use the raid's ServerId as the idempotency key.
        string requestId = "raid-" + raid.ServerId;
        store.GiveTarCoins(sessionId, ModId, PerSurvivedRaid, "Survived a raid", requestId);
    }
}
