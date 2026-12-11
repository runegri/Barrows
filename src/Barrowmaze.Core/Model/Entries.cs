using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Model;

// Value types stored in tables. Text may contain placeholders, see TextExpander.

/// <summary>A monster table row. Count null means "some" (e.g. Rot Grubs).</summary>
public sealed record MonsterEntry(string Name, IntRange? Count = null)
{
    public MonsterEntry(string name, int min, int max) : this(name, new IntRange(min, max)) { }
    public override string ToString() => Count is null ? Name : $"{Name} ({Count})";
}

/// <summary>Step 3 door type. Seal describes what a sealed door is sealed with; null means the door has no state roll (portcullis).</summary>
public sealed record DoorTypeEntry(string Name, string? Seal, bool StairsPossible = true, string? Note = null)
{
    public bool HasState => Seal is not null;
    public override string ToString() => Name;
}

/// <summary>Table 3B door state. ShowsSeal adds the door type's seal, e.g. "Sealed (wax)".</summary>
public sealed record DoorStateEntry(string Name, bool ShowsSeal = false)
{
    public override string ToString() => Name;
}

/// <summary>Where a feature or contents result leads to grave goods.</summary>
public sealed record GoodsLink(double Chance = 1, GraveGoodsType? ForcedType = null);

/// <summary>Step 4 entrance feature (also used for "Unique Feature" in step 5).</summary>
public sealed record FeatureEntry(string Text, GoodsLink? GraveGoods = null)
{
    public override string ToString() => Text;
}

public enum ContentsSpecial { None, UniqueFeature, Plundered }

/// <summary>Step 5 crypt contents.</summary>
public sealed record ContentsEntry(string Text, bool Monster = false, bool Trap = false, bool HasTreasure = false, ContentsSpecial Special = ContentsSpecial.None)
{
    public override string ToString() => Text;
}

public enum GraveGoodsType { Amphora, Goblet, Jewelry, Coin, Gems, Scrolls, MagicItem }

/// <summary>Grave goods sub-table row: a description and an optional value bonus.</summary>
public sealed record GoodsDetail(string Description, Money? Bonus = null)
{
    public override string ToString() => Bonus is null ? Description : $"{Description} (+{Bonus})";
}
