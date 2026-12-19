using SPTarkov.Server.Core.Models.Spt.Mod;

namespace ExamplePaidAction.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.example.paidaction.server";
    public string Name { get; init; } = "Example Paid Action";
    public string Author { get; init; } = "example";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; } =
        new Dictionary<string, SemanticVersioning.Range> { { "com.hj.expansionstore.server", new("~1.0.0") } };
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; } = false;
}
