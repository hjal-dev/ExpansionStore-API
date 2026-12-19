using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Api;

[Injectable(InjectionType.Singleton)]
public partial class StoreApi
{
    public const int Version = 3;

    private readonly object _lock = new object();
    private readonly Dictionary<string, RewardKind> _rewards = new Dictionary<string, RewardKind>();
    private readonly Dictionary<string, RequirementKind> _requirements = new Dictionary<string, RequirementKind>();

    private readonly List<StoreAddon> _addons = new List<StoreAddon>();
    private readonly Dictionary<string, LivePrice> _livePrices = new Dictionary<string, LivePrice>();
    private readonly HashSet<string> _hiddenCards = new HashSet<string>();
    private bool _closed;
    private readonly List<TarCoinEarnings> _earnings = new List<TarCoinEarnings>();
    private ITarCoinBank? _bank;
    private IStoreBackend? _backend;
    private readonly Dictionary<string, TokenKind> _tokens = new Dictionary<string, TokenKind>();
    private readonly List<StoreSale> _sales = new List<StoreSale>();
    private readonly Dictionary<string, DiscountCode> _codes = new Dictionary<string, DiscountCode>();
    private Dictionary<string, StoreCard>? _cardsByOffer;

    private static readonly HashSet<string> BuiltInTokens = new HashSet<string>
    {
        StoreToken.TaskSkip,
        StoreToken.UpgradeSkip,
        StoreToken.CraftSkip,
        StoreToken.Prestige,
    };

    public event Action<MongoId, StorePurchase>? OnPurchased;

    private readonly List<string> _unreported = new List<string>();
    private Action<string>? _warn;

    public void ReportTo(Action<string> warn)
    {
        lock (_lock)
        {
            _warn = warn;
            foreach (string message in _unreported)
            {
                warn(message);
            }
            _unreported.Clear();
        }
    }

    private void Report(StoreAddon addon)
    {
        string message = "add-on '" + addon.Id + "' by '" + addon.Author + "' skipped: " + addon.Problems[addon.Problems.Count - 1];
        if (_warn != null)
        {
            _warn(message);
        }
        else
        {
            _unreported.Add(message);
        }
    }

    public bool Register(StoreAddon addon)
    {
        lock (_lock)
        {
            if (_closed)
            {
                addon.Problems.Add("it was registered after the store was built. Register it in OnLoadAsync with OnLoadOrder.PostLoad");
                Report(addon);
                return false;
            }

            foreach (StoreAddon other in _addons)
            {
                if (other.Id == addon.Id)
                {
                    addon.Problems.Add("another mod already registered the id '" + addon.Id + "'");
                    Report(addon);
                    return false;
                }
            }

            _addons.Add(addon);
            return addon.Problems.Count == 0;
        }
    }

    public List<StoreAddon> CloseRegistration()
    {
        lock (_lock)
        {
            _closed = true;
            return new List<StoreAddon>(_addons);
        }
    }

    public void ConnectBank(ITarCoinBank bank)
    {
        _bank = bank;
    }

    public void ConnectBackend(IStoreBackend backend)
    {
        _backend = backend;
    }

    private static CardResult Fail(string error, string message)
    {
        CardResult result = new CardResult();
        result.Error = error;
        result.Message = message;
        return result;
    }

    public bool AddReward(RewardKind kind)
    {
        if (string.IsNullOrWhiteSpace(kind.Id))
        {
            return false;
        }

        lock (_lock)
        {
            return _rewards.TryAdd(kind.Id, kind);
        }
    }

    public bool AddRequirement(RequirementKind kind)
    {
        if (string.IsNullOrWhiteSpace(kind.Id))
        {
            return false;
        }

        lock (_lock)
        {
            return _requirements.TryAdd(kind.Id, kind);
        }
    }

    public RewardKind? FindReward(string id)
    {
        lock (_lock)
        {
            return _rewards.TryGetValue(id, out RewardKind? kind) ? kind : null;
        }
    }

    public RequirementKind? FindRequirement(string id)
    {
        lock (_lock)
        {
            return _requirements.TryGetValue(id, out RequirementKind? kind) ? kind : null;
        }
    }

    public List<RewardKind> GetRewards()
    {
        lock (_lock)
        {
            return new List<RewardKind>(_rewards.Values);
        }
    }

    public List<RequirementKind> GetRequirements()
    {
        lock (_lock)
        {
            return new List<RequirementKind>(_requirements.Values);
        }
    }
}
