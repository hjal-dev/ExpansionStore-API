namespace ExpansionStore.Api;

public static class StoreTabs
{
    public const string Hot = "6a4a25c93f6f25450e4ace3f";
    public const string ThemedBundles = "6a1ddf3dbcf46cf423111064";
    public const string FullOutfits = "6a1d8a6fe87f5b76b1ea30c6";
    public const string Uppers = "6a1c7725d64b574bd0de8fb8";
    public const string Lowers = "6a1c9b27902a0657c3b36043";
    public const string Stash = "69cba5670ca6525907a17792";
    public const string BattlePass = "6a63626830639f94292e2817";
    public const string KordBreach = "6a6363d46f1ea57420567671";
    public const string HideoutItems = "6a99ac443c5ee73e7cab6c30";
    public const string Tokens = "7d1c5e0b9a2f4e6d8c3b1a90";
    public const string Hideout = "6a99ac443c5ee73e7cab6c26";
    public const string Voice = "69fdbdbc25c209037f6039c8";
    public const string SpecialOffers = "69cba3daa29c01d6552090ad";
    public const string HideoutWalls = "66b0e1a7c3d94f2b8e5a1c02";
    public const string HideoutFloors = "66b0e1a7c3d94f2b8e5a1c03";
    public const string HideoutCeilings = "66b0e1a7c3d94f2b8e5a1c04";
    public const string RangeMarks = "66b0e1a7c3d94f2b8e5a1c05";
    public const string UpgradeKits = "5e1d7c3a9b2f4e6d8c3b2a01";
    public const string CraftingKits = "5e1d7c3a9b2f4e6d8c3b2a02";
    public const string StarterKits = "85ba2e6ddf50936c75a3c312";
    public const string EndgameKits = "f35eb34608f7dd51f15c3bdf";
    public const string OtherKits = "7b63f45038abbab81cb9e5a3";
    public const string Weapons = "fe3cf122fd262884d7672597";
}

public static class StoreParentTabs
{
    public const string Apparel = "69cba38637ac2c6af8dacf42";
    public const string HideoutStyles = "66b0e1a7c3d94f2b8e5a1c01";
    public const string Kits = "826b845744bccd8a5fbe130b";
}

public enum StorePosition
{
    Top,
    Bottom,
}

public static class CardSize
{
    public const string Square = "1:1";
    public const string Wide = "1:2";
    public const string Tall = "2:1";
    public const string BigSquare = "2:2";
    public const string Large = "2:4";
    public const string Banner = "1:4";

    public static bool IsKnown(string? size)
    {
        return size == Square || size == Wide || size == Tall || size == BigSquare || size == Large || size == Banner;
    }
}

public static class CardTag
{
    public const string New = "NEW";
    public const string Sale = "SALE";
    public const string Hot = "HOT";
    public const string Limited = "LIMITED";
}

public static class StoreToken
{
    public const string TaskSkip = "taskSkip";
    public const string UpgradeSkip = "upgradeSkip";
    public const string CraftSkip = "craftSkip";
    public const string Prestige = "prestige";
}

public static class ProductTint
{
    public const string Normal = "";
    public const string Light = "light";
    public const string Off = "off";
}
