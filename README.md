# Barrowmaze Crypt Generator

Blazor WebAssembly generator for the Barrow Mound Random Crypt Generator. .NET 11.

## Run

    dotnet run --project src/Barrowmaze.Web

Every crypt has its own link: `http://localhost:5076/?seed=761624&level=4-6&rooms=8`. `level` is `1-3`, `4-6` or `7-10`; `rooms` is the total number of rooms including the entrance, 2 to 12. Leave either out for a random value (rooms then follows the PDF: 2–5). Opening the page without a seed makes a new one and puts it in the address bar. Back and Forward move between crypts, and **Copy link** copies the current one. Parsing and formatting live in `CryptQuery` (Core).

## Build and test

    dotnet build
    dotnet test

## Projects

- `src/Barrowmaze.Core` – seeded RNG, weighted tables, content registry, validator, geomorph model and ASCII parser, map layout. No UI.
- `src/Barrowmaze.Content` – all tables and geomorphs as C# code. Edit here to extend.
- `src/Barrowmaze.Rendering` – turns a geomorph (`GeometryBuilder`) or a whole crypt layout (`CryptMapBuilder`) into drawable geometry. Pure C#, no UI.
- `src/Barrowmaze.Web` – Blazor WebAssembly app: crypt map and worksheet (`/`), geomorph gallery (`/geomorphs`).
- `tests/` – xUnit tests. `Barrowmaze.Content.Tests` validates all content, so a broken edit fails the tests.

## Adding content

Add a line to a table in `src/Barrowmaze.Content/Tables`:

    r.Table<string>(TableIds.CryptCondition)
     .Add("Dry", weight: 4)          // PDF range 1–4 on a d6
     .Add("Flooded with water (ankle deep)")
     .Add("Flooded with water (knee deep)");

- `weight` replaces the PDF's die range (default 1).
- Text placeholders: `{2-40}` a number, `{table-id}` a pick from a table, `{table-id@level}` a pick from the table for the crypt's level band (e.g. `monsters-4-6`).
- `PickFrom("other-table")` links to another table, `PickAgain` picks again.
- A new table: create a file with a `Register` method and call it from `CoreContent.cs`.
- Homebrew: make your own `IContentPack` and use `registry.Extend<T>("id")` to add to an existing table.

## Geomorphs

Room shapes live in `src/Barrowmaze.Content/Geomorphs` as ASCII art, one character per 10' square. Maps draw a 5' grid: two small squares per character, with the 10' lines slightly stronger. **Export map** under the map downloads it as a WebP image at 100 px per 5' square (200 px per character), drawn in the browser from the same SVG (`MapExport` in Rendering, `exportMapWebp` in `wwwroot/js/app.js`).

    public static readonly Geomorph Chamber6 = Geomorph.Parse("chamber-6", "Chamber 6", GeomorphKind.Chamber, """
        /#\.
        ###D
        \#/.
        """);

| Char | Meaning |
|------|---------|
| `.` or space | rock |
| `#` | floor |
| `A` | burial alcove (floor, drawn with a niche) |
| `/` | floor, corner cut diagonally: north-west if there is floor to the south and east, otherwise south-east |
| `\` | floor, corner cut diagonally: north-east if there is floor to the south and west, otherwise south-west |
| `(` | floor, rounded corner: north-west if there is floor to the south, otherwise south-west |
| `)` | floor, rounded corner: north-east if there is floor to the south, otherwise south-east |
| `S` | stairs (entrances) |
| `D` | door |
| `+` | open exit (passages) |

`S`, `D` and `+` are not floor: each must touch exactly one floor square (not diagonally) and becomes an exit on that square, facing the marker. Mistakes throw a clear error naming the geomorph, row and column. Add `.AsCircle()` to draw the room as a circle inside its squares (Chamber 3).

To add a geomorph: add a field like the one above to `EntranceGeomorphs` or `ChamberGeomorphs` and include it in that class's `All` list (each geomorph then gets weight 1 in its table), or add it from your own content pack with `registry.Extend<Geomorph>(TableIds.ChamberGeomorph).Add(myGeomorph)`. It shows up on the `/geomorphs` page.

## Map layout

The map is laid out automatically from the seed (`src/Barrowmaze.Core/Layout/LayoutEngine.cs`), right after the geomorphs are picked:

1. The entrance goes at the origin, unrotated, stairs facing south. The stairs cell is kept free.
2. Each further chamber attaches by its door (a passage geomorph by its first open exit) to a free cell next to a straight wall of a placed tile. That cell becomes a 10' passage, and the chamber is turned so its door faces the wall. Tiles always keep at least one square of rock between them, diagonals included.
3. Places to attach are tried in this order, each group shuffled by the seed: free open ends of passage geomorphs, then the ends of one-square-wide arms on any room, then the walls of the entrance and of the latest chamber, then all other walls. An arm end is a full floor square with exactly one floor neighbour (`Geomorph.ArmTips()`); each arm end left unused becomes a burial alcove (drawn like the alcoves in rooms) or rubble (a collapsed passage), rolled from the seed on its own stream. The alcove chance is `CryptLayout.AlcoveChance` (0.75) in `LayoutModel.cs`.
4. If nothing fits, a straight corridor of 2–6 squares is run out from a wall and ends in a secret door ("S" on the map). With the current geomorphs this has not been needed in 2000 test seeds.

Layout uses its own random stream (`Rng.Fork("layout")`), so changing it never changes table results for a seed; a test (`Table_picks_are_unchanged_by_layout`) guards this.

What to tweak:
- Corridor lengths for the fallback: `LayoutEngine.MinSecretCorridor` / `MaxSecretCorridor`.
- Which walls are preferred: `Candidates` in `LayoutEngine`.
- The look (colours, wall width, water, hover): the `.crypt-map` rules in `wwwroot/css/app.css`; the drawing itself is `Components/CryptMap.razor`.

On the map, flooded crypts show wavy water (sparse for ankle deep, dense for knee deep). Hover a chamber to highlight it; click to jump to it on the worksheet.
