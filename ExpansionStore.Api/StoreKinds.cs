using System.Text.Json.Serialization;

namespace ExpansionStore.Api;

public delegate string? CheckReward(OfferContext context);

public delegate void DeliverReward(OfferContext context);

public delegate string? CheckRequirement(OfferContext context);

public class RewardKind
{
    public RewardKind(string id, string name, DeliverReward deliver)
    {
        Id = id;
        Name = name;
        Deliver = deliver;
    }

    [JsonPropertyName("id")]
    public string Id { get; }

    [JsonPropertyName("name")]
    public string Name { get; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("fields")]
    public List<StoreField> Fields { get; set; } = new List<StoreField>();

    [JsonIgnore]
    public CheckReward? Check { get; set; }

    [JsonIgnore]
    public DeliverReward Deliver { get; }
}

public class RequirementKind
{
    public RequirementKind(string id, string name, CheckRequirement check)
    {
        Id = id;
        Name = name;
        Check = check;
    }

    [JsonPropertyName("id")]
    public string Id { get; }

    [JsonPropertyName("name")]
    public string Name { get; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("fields")]
    public List<StoreField> Fields { get; set; } = new List<StoreField>();

    [JsonIgnore]
    public CheckRequirement Check { get; }
}
