using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Content.Geomorphs;

/// <summary>
/// Table 1: Crypt Entrance geomorphs. Legend: <c>#</c> floor, <c>.</c> rock, <c>/ \</c> cut corner,
/// <c>( )</c> rounded corner, <c>A</c> burial alcove, <c>S</c> stairs, <c>D</c> door, <c>+</c> open exit.
/// </summary>
public static class EntranceGeomorphs
{
    public static readonly Geomorph Entrance1 = Geomorph.Parse("entrance-1", "Entrance 1", GeomorphKind.Entrance, """
        ..#.
        .##.
        ####
        ..S.
        """);

    public static readonly Geomorph Entrance2 = Geomorph.Parse("entrance-2", "Entrance 2", GeomorphKind.Entrance, """
        .#..
        .##.
        ####
        .##.
        .S..
        """);

    public static readonly Geomorph Entrance3 = Geomorph.Parse("entrance-3", "Entrance 3", GeomorphKind.Entrance, """
        ..#..
        .###.
        #####
        .###.
        ..S..
        """);

    public static readonly Geomorph Entrance4 = Geomorph.Parse("entrance-4", "Entrance 4", GeomorphKind.Entrance, """
        .#.
        ###
        .#.
        ###
        .S.
        """);

    public static readonly Geomorph Entrance5 = Geomorph.Parse("entrance-5", "Entrance 5", GeomorphKind.Entrance, """
        ..#..
        ./#\.
        #####
        .\#/.
        ..S..
        """);

    public static readonly Geomorph Entrance6 = Geomorph.Parse("entrance-6", "Entrance 6", GeomorphKind.Entrance, """
        ..#..
        ./#\.
        .###.
        #####
        .###.
        .\#/.
        ..S..
        """);

    public static readonly Geomorph Entrance7 = Geomorph.Parse("entrance-7", "Entrance 7", GeomorphKind.Entrance, """
        ..#..
        ./#\.
        #####
        .\#/.
        ..#..
        ..S..
        """);

    public static readonly Geomorph Entrance8 = Geomorph.Parse("entrance-8", "Entrance 8", GeomorphKind.Entrance, """
        (###)
        #####
        #####
        #####
        (###)
        ..S..
        """);

    public static IReadOnlyList<Geomorph> All =>
        [Entrance1, Entrance2, Entrance3, Entrance4, Entrance5, Entrance6, Entrance7, Entrance8];
}
