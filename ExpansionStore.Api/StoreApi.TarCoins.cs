using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;

namespace ExpansionStore.Api;

public partial class StoreApi
{
    public bool AddToken(string id, string name, string description = "", string icon = "")
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64 || BuiltInTokens.Contains(id))
        {
            return false;
        }

        lock (_lock)
        {
            return _tokens.TryAdd(id, new TokenKind(id, name, description, icon));
        }
    }

    public TokenKind? FindToken(string id)
    {
        lock (_lock)
        {
            return _tokens.TryGetValue(id, out TokenKind? kind) ? kind : null;
        }
    }

    public List<TokenKind> GetTokenKinds()
    {
        lock (_lock)
        {
            return new List<TokenKind>(_tokens.Values);
        }
    }

    public Dictionary<string, int> GetTokens(MongoId sessionId)
    {
        return _backend == null ? new Dictionary<string, int>() : _backend.GetTokens(sessionId);
    }

    public int GetTokens(MongoId sessionId, string tokenId)
    {
        Dictionary<string, int> all = GetTokens(sessionId);
        return all.TryGetValue(tokenId, out int count) ? count : 0;
    }

    public CardResult GiveTokens(MongoId sessionId, string tokenId, int count, string requestId)
    {
        return ChangeTokens(sessionId, tokenId, count, count, requestId);
    }

    public CardResult UseToken(MongoId sessionId, string tokenId, int count, string requestId)
    {
        return ChangeTokens(sessionId, tokenId, count, -count, requestId);
    }

    private CardResult ChangeTokens(MongoId sessionId, string tokenId, int count, int change, string requestId)
    {
        if (count < 1 || count > 100000)
        {
            return Fail("bad_request", "the count must be between 1 and 100000");
        }

        if (FindToken(tokenId) == null)
        {
            return Fail("unknown_token", "no token '" + tokenId + "', add it with AddToken first");
        }

        if (_backend == null)
        {
            return Fail("not_ready", "the store isn't ready yet, change tokens after the server has loaded");
        }

        return _backend.ChangeTokens(sessionId, tokenId, change, requestId ?? "");
    }

    public bool AddEarnings(string id, string name, Func<PmcData, long> calculate)
    {
        lock (_lock)
        {
            foreach (TarCoinEarnings other in _earnings)
            {
                if (other.Id == id)
                {
                    return false;
                }
            }

            _earnings.Add(new TarCoinEarnings(id, name, calculate));
            return true;
        }
    }

    public List<TarCoinEarnings> GetEarnings()
    {
        lock (_lock)
        {
            return new List<TarCoinEarnings>(_earnings);
        }
    }

    public long GetTarCoins(MongoId sessionId)
    {
        return _bank == null ? 0 : _bank.GetBalance(sessionId);
    }

    public HashSet<string> GetSkippedTasks(PmcData pmc)
    {
        return _bank == null ? new HashSet<string>() : _bank.GetSkippedTasks(pmc);
    }

    public TarCoinResult GiveTarCoins(MongoId sessionId, string modId, int amount, string reason, string requestId)
    {
        return ChangeTarCoins(sessionId, modId, amount, amount, reason, requestId);
    }

    public TarCoinResult TakeTarCoins(MongoId sessionId, string modId, int amount, string reason, string requestId)
    {
        return ChangeTarCoins(sessionId, modId, amount, -(long)amount, reason, requestId);
    }

    private TarCoinResult ChangeTarCoins(MongoId sessionId, string modId, int amount, long change, string reason, string requestId)
    {
        TarCoinChange request = new TarCoinChange();
        request.ModId = modId ?? "";
        request.ModName = FindName(request.ModId);
        request.Amount = amount < 1 ? 0 : change;
        request.Reason = reason ?? "";
        request.RequestId = requestId ?? "";
        if (_bank == null)
        {
            TarCoinResult early = new TarCoinResult();
            early.Error = "not_ready";
            early.Message = "the store isn't ready yet, change TarCoins after the server has loaded";
            return early;
        }

        return _bank.Change(sessionId, request);
    }
}
