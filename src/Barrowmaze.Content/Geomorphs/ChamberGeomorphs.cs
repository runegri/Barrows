using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Content.Geomorphs;

/// <summary>
/// Table 2: Crypt Chamber geomorphs. Legend: <c>#</c> floor, <c>.</c> rock, <c>/ \</c> cut corner,
/// <c>( )</c> rounded corner, <c>A</c> burial alcove, <c>S</c> stairs, <c>D</c> door, <c>+</c> open exit.
/// </summary>
public static class ChamberGeomorphs
{
    public static readonly Geomorph Chamber1 = Geomorph.Parse("chamber-1", "Chamber 1", GeomorphKind.Chamber, """
        ##.
        ##D
        """);

    public static readonly Geomorph Chamber2 = Geomorph.Parse("chamber-2", "Chamber 2", GeomorphKind.Chamber, """
        ##.
        ##D
        ##.
        """);

    /// <summary>Circular room.</summary>
    public static readonly Geomorph Chamber3 = Geomorph.Parse("chamber-3", "Chamber 3", GeomorphKind.Chamber, """
        (#).
        ###D
        (#).
        """).AsCircle();

    public static readonly Geomorph Chamber4 = Geomorph.Parse("chamber-4", "Chamber 4", GeomorphKind.Chamber, """
        ###.
        ###D
        ###.
        """);

    public static readonly Geomorph Chamber5 = Geomorph.Parse("chamber-5", "Chamber 5", GeomorphKind.Chamber, """
        /###\.
        #####D
        \###/.
        """);

    public static readonly Geomorph Chamber6 = Geomorph.Parse("chamber-6", "Chamber 6", GeomorphKind.Chamber, """
        /#\.
        ###D
        \#/.
        """);

    /// <summary>Burial alcoves along the top and bottom walls.</summary>
    public static readonly Geomorph Chamber7 = Geomorph.Parse("chamber-7", "Chamber 7", GeomorphKind.Chamber, """
        AAAA.
        ####.
        ####D
        ####.
        AAAA.
        """);

    /// <summary>Narrow connecting passage.</summary>
    public static readonly Geomorph Chamber8 = Geomorph.Parse("chamber-8", "Chamber 8", GeomorphKind.Chamber, """
        .+.
        .#.
        .#.
        .+.
        """);
/*
        ..#..
        .###.
        .#A#D
    """);*/
    
    
    public static IReadOnlyList<Geomorph> All =>
        [Chamber1, Chamber2, Chamber3, Chamber4, Chamber5, Chamber6, Chamber7, Chamber8];
}
