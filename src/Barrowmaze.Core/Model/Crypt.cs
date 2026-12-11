using Barrowmaze.Core.Content;
using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Tables;

namespace Barrowmaze.Core.Model;

/// <summary>A generated crypt: the data shown on the worksheet.</summary>
public sealed class Crypt
{
    public required string Seed { get; init; }
    public PartyTier Level { get; set; }
    public string Condition { get; set; } = "";
    public Door Door { get; set; } = new();
    public List<Chamber> Chambers { get; } = [];
    public bool Plundered { get; set; }
    public string? PlunderedOccupants { get; set; }
    public PickLog Log { get; init; } = new();

    /// <summary>The map: where each chamber's geomorph sits and how they connect. Set by the layout step.</summary>
    public CryptLayout? Layout { get; set; }

    public Chamber Entrance => Chambers[0];
}

public sealed class Door
{
    public DoorTypeEntry? Type { get; set; }
    public string? State { get; set; }
    public bool HasStairs { get; set; }

    public override string ToString()
    {
        if (Type is null) return "";
        var parts = new List<string> { Type.Name };
        if (State is not null) parts.Add(State.ToLowerInvariant());
        if (HasStairs) parts.Add("10' descending staircase beyond");
        return string.Join(", ", parts);
    }
}

public sealed class Chamber
{
    public required int Number { get; init; }
    public bool IsEntrance => Number == 1;
    public required Geomorph Geomorph { get; set; }
    public ContentsEntry? Contents { get; set; }
    public FeatureEntry? Feature { get; set; }
    public MonsterResult? Monster { get; set; }
    public List<GraveGoods> GraveGoods { get; } = [];
    public string? Trap { get; set; }
    public bool Plundered { get; set; }

    // Set by step 5 (and features), consumed by steps 6–8.
    public bool NeedsMonster { get; set; }
    public bool NeedsTrap { get; set; }
    public List<GoodsLink> PendingGoods { get; } = [];

    public string Name => IsEntrance ? "Crypt Entrance 1" : $"Chamber {Number}";
}

public sealed record MonsterResult(MonsterEntry Entry, int? Count)
{
    public override string ToString() => Count is null ? Entry.Name : $"{Entry.Name} ×{Count}";
}

public sealed class GraveGoods
{
    public required GraveGoodsType Type { get; init; }
    public required Money Value { get; init; }
    public string? Kind { get; init; }
    public GoodsDetail? Exceptional { get; init; }

    public static string Label(GraveGoodsType type) => type switch
    {
        GraveGoodsType.Scrolls => "Ancient Scrolls and Manuscripts",
        GraveGoodsType.MagicItem => "Random Magic Item",
        _ => type.ToString(),
    };

    public override string ToString()
    {
        var name = Kind is null ? Label(Type) : $"{Label(Type)}: {Kind}";
        if (Type == GraveGoodsType.MagicItem) return name + " (GM's choice)";
        var text = $"{name}, {Value}";
        return Exceptional is null ? text : $"{text}; exceptional: {Exceptional}";
    }
}
