using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Commerce;

namespace ExampleCamoStore;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class CamoStoreKinds(StoreApi store, MailSendService mail, TemplateTable templates) : IOnLoad
{
    private const long MailSeconds = 7 * 24 * 60 * 60;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        RewardKind mystery = new RewardKind("camostore.mystery", "Mystery item", GiveMystery);
        mystery.Description = "Sends one random item out of three.";
        mystery.Check = CheckMystery;
        mystery.Fields.Add(new StoreField("first", "First item", FieldType.Item));
        mystery.Fields.Add(new StoreField("second", "Second item", FieldType.Item));
        mystery.Fields.Add(new StoreField("third", "Third item", FieldType.Item));
        mystery.Fields.Add(new StoreField("count", "How many", FieldType.Number) { Default = "1" });
        store.AddReward(mystery);

        RequirementKind quest = new RequirementKind("camostore.quest", "Task completed", CheckQuest);
        quest.Description = "Locked until the player has finished a task.";
        quest.Fields.Add(new StoreField("quest", "Task", FieldType.Quest));
        store.AddRequirement(quest);

        return Task.CompletedTask;
    }

    private static List<string> ReadItems(OfferContext offer)
    {
        List<string> items = new List<string>();
        foreach (string field in new string[] { "first", "second", "third" })
        {
            string item = offer.GetText(field);
            if (item.Length > 0)
            {
                items.Add(item);
            }
        }

        return items;
    }

    private string? CheckMystery(OfferContext offer)
    {
        List<string> items = ReadItems(offer);
        if (items.Count == 0)
        {
            return "no items were picked for it";
        }

        foreach (string item in items)
        {
            if (!MongoId.IsValidMongoId(item) || !templates.Items.ContainsKey(new MongoId(item)))
            {
                return "item " + item + " isn't on this server";
            }
        }

        return null;
    }

    private void GiveMystery(OfferContext offer)
    {
        List<string> items = ReadItems(offer);
        string picked = items[Random.Shared.Next(items.Count)];

        Item item = new Item
        {
            Id = new MongoId(),
            Template = new MongoId(picked),
            Upd = new Upd(),
        };
        item.Upd.StackObjectsCount = Math.Max(1, offer.GetNumber("count"));

        mail.SendSystemMessageToPlayer(offer.SessionId, "Example Camo Store: " + offer.OfferName, new List<Item> { item }, MailSeconds);
    }

    private string? CheckQuest(OfferContext offer)
    {
        string questId = offer.GetText("quest");
        List<QuestStatus>? quests = offer.Profile.CharacterData?.PmcData?.Quests;
        if (quests != null)
        {
            foreach (QuestStatus quest in quests)
            {
                if (quest.QId.ToString() == questId && quest.Status == QuestStatusEnum.Success)
                {
                    return null;
                }
            }
        }

        string name = questId;
        if (MongoId.IsValidMongoId(questId) && templates.Quests.TryGetValue(new MongoId(questId), out Quest? template))
        {
            name = template.QuestName ?? questId;
        }

        return "task " + name;
    }
}
