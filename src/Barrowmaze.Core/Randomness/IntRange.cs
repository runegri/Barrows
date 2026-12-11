namespace Barrowmaze.Core.Randomness;

/// <summary>An inclusive quantity range such as 6–12 tomb robbers. Replaces dice notation.</summary>
public readonly record struct IntRange
{
    public IntRange(int min, int max)
    {
        if (min < 0) throw new ArgumentOutOfRangeException(nameof(min), "Min cannot be negative.");
        if (max < min) throw new ArgumentException($"Max ({max}) must be >= min ({min}).");
        Min = min;
        Max = max;
    }

    public int Min { get; }
    public int Max { get; }

    /// <summary>A fixed quantity, e.g. one Black Pudding.</summary>
    public static IntRange Exactly(int value) => new(value, value);

    public int Pick(IRng rng) => rng.Between(Min, Max);

    public override string ToString() => Min == Max ? $"{Min}" : $"{Min}–{Max}";

    public static implicit operator IntRange(int value) => Exactly(value);
}
