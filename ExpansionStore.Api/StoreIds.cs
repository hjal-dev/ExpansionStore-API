using System.Security.Cryptography;
using System.Text;

namespace ExpansionStore.Api;

public static class StoreIds
{
    public static string Card(string addonId, string cardId)
    {
        return Make(addonId, "card", cardId);
    }

    public static string Tab(string addonId, string tabId)
    {
        return Make(addonId, "tab", tabId);
    }

    public static string Page(string addonId, string tabId)
    {
        return Make(addonId, "page", tabId);
    }

    public static string Picture(string addonId, string picture)
    {
        return Make(addonId, "picture", picture);
    }

    private static string Make(string addonId, string kind, string id)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes("expansionstore|" + addonId + "|" + kind + "|" + id));
        return Convert.ToHexString(hash, 0, 12).ToLowerInvariant();
    }
}
