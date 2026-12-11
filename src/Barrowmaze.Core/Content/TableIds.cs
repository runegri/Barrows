namespace Barrowmaze.Core.Content;

/// <summary>
/// Ids of the tables the generation steps use. Content files register tables under these ids.
/// Tables with a level suffix exist once per band, e.g. "monsters-1-3", "monsters-4-6", "monsters-7-10".
/// </summary>
public static class TableIds
{
    // Step 1
    public const string EntranceGeomorph = "entrance-geomorph";
    public const string ChamberGeomorph = "chamber-geomorph";
    // Step 2
    public const string CryptCondition = "crypt-condition";
    // Step 3
    public const string DoorType = "door-type";
    public const string DoorState = "door-state";
    // Step 4
    public const string EntranceFeature = "entrance-feature";
    // Step 5
    public const string CryptContents = "crypt-contents";
    public const string PlunderedOccupants = "plundered-occupants";
    // Step 6
    public const string LevelBand = "level-band";
    public const string Monsters = "monsters"; // + "-1-3" etc.
    // Step 7
    public const string GraveGoodsType = "grave-goods-type";
    public const string CoinType = "coin-type";
    public const string GraveGoodsValue = "grave-goods-value"; // + "-1-3" etc.
    /// <summary>Optional per goods type: always picked, e.g. "grave-goods-kind-jewelry".</summary>
    public const string GraveGoodsKind = "grave-goods-kind";
    /// <summary>Optional per goods type: picked when exceptional, e.g. "grave-goods-exceptional-gems".</summary>
    public const string GraveGoodsExceptional = "grave-goods-exceptional";
    // Step 8
    public const string Trap = "trap";

    public static string ForLevel(string baseId, PartyTier level) => $"{baseId}-{level.Suffix()}";

    public static string ForGoods(string baseId, Model.GraveGoodsType type) => $"{baseId}-{type.ToString().ToLowerInvariant()}";
}
