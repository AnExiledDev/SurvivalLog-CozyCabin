using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace CozyCabin.Core;

/// <summary>The ids of one piece's rows: the recipe crafts the package item, and the package's unpack action and effect place the furniture.</summary>
public sealed record RowIds(int Item, int Furniture, int Recipe, int Action, int Effect);

/// <summary>A button on a seat: its rows in the furniture button, action and effect tables, which all use one id.</summary>
public sealed record SeatButton(int Id, bool IsNap);

/// <summary>
/// What the player sets for one piece. Materials is written as id:count pairs, "20102:1, 20104:1". Returns is what
/// taking the piece down gives back, written the same way: blank gives back ReturnPercent of the materials, "none"
/// nothing. The rest is only used by the pieces that have it: heat, power use and burn rate by the two that heat, and
/// the relax and nap numbers by the seats.
/// </summary>
public sealed record PieceSettings(
    string Materials,
    int CraftLevel,
    int ShopPrice,
    int ShopStock,
    int ReturnPercent = MaterialList.DefaultReturnPercent,
    string Returns = "",
    int Heat = 0,
    int PowerUse = 0,
    float BurnRate = 0f,
    int RelaxMinutes = 0,
    int RelaxMorale = 0,
    int RelaxStamina = 0,
    int RelaxPerDay = 0,
    float NapStamina = 0f);

/// <summary>One piece the mod adds: its own ids, model and text, the stock piece its rows are copied from, and the settings it starts with.</summary>
public sealed record PieceKind
{
    public Phrase Title { get; init; }

    public Phrase Description { get; init; }

    /// <summary>The English name, for the log.</summary>
    public string Name => Title.En;

    /// <summary>"Fireplace": the middle of each text key, CozyCabin_Fireplace_Name.</summary>
    public string Part { get; init; } = "";

    public RowIds Ids { get; init; } = new(0, 0, 0, 0, 0);

    /// <summary>The stock piece whose rows ours are copied from. A save holds its ids in place of ours.</summary>
    public RowIds Stock { get; init; } = new(0, 0, 0, 0, 0);

    /// <summary>The stock prefab the model is built on. It brings the points a character stands, sits and lies at.</summary>
    public string StockPrefab { get; init; } = "";

    /// <summary>The first of the stock piece's eight coloured packages and recipes, one per dye in a row. 0 for a piece that takes no dye.</summary>
    public int StockDyedItem { get; init; }

    public int StockDyedRecipe { get; init; }

    public bool TakesDye => StockDyedItem != 0;

    /// <summary>The kind of spot it goes on: 1 small, 2 medium, 4 wall.</summary>
    public int SpotType { get; init; }

    /// <summary>The box that stands there until it is unpacked.</summary>
    public string BoxPrefab { get; init; } = "P_WoodBox_01";

    /// <summary>The buttons of a seat. A piece with none keeps the stock piece's buttons, unless it <see cref="IsPlain"/>.</summary>
    public IReadOnlyList<SeatButton> Buttons { get; init; } = Array.Empty<SeatButton>();

    /// <summary>Only there to look at: it leaves out the stock piece's buttons, and people walk over it.</summary>
    public bool IsPlain { get; init; }

    /// <summary>Its row in the electrical table, which says how fast it burns fuel. 0 for a piece that burns none.</summary>
    public int BurnerId { get; init; }

    public bool BurnsFuel => BurnerId != 0;

    public bool IsOnWall => SpotType == 4;

    /// <summary>Heats its area, and glows while it does.</summary>
    public bool Glows { get; init; }

    public bool UsesPower => Glows && !BurnsFuel;

    /// <summary>Moves while someone sits in it.</summary>
    public bool Rocks { get; init; }

    /// <summary>The prefab the furniture row names. The game has none by this name; the mod hands it the piece's own model.</summary>
    public string ResName => "P_CozyCabin_" + Part;

    /// <summary>The model inside the DLL.</summary>
    public string ModelFile => Part + ".glb";

    /// <summary>A picture of the painted parts inside the DLL: Picture("D") is Fireplace_D.jpg.</summary>
    public string Picture(string name) => $"{Part}_{name}.jpg";

    /// <summary>The icon inside the DLL, and its file name where the web UI looks for it.</summary>
    public string IconFile => $"UI_Item_Icon_CozyCabin_{Part}.png";

    /// <summary>The icon's mask inside the DLL: white where the piece takes a dye.</summary>
    public string IconMaskFile => IconFile.Replace(".png", "_Mask.png");

    /// <summary>Where the web UI finds the icon, written the way the game writes its own (from a page two folders below WebUI).</summary>
    public string WebIcon => "../../" + PieceRows.WebIconFolder + "/" + IconFile;

    /// <summary>What the save's name field starts with while this piece is saved as its stock piece.</summary>
    public string SaveMarker => $"{SaveTwin.MarkerStart}.{Part}:";

    public PieceSettings Defaults { get; init; } = new("", 0, 0, 0);

    public string Key(string part) => $"CozyCabin_{Part}_{part}";

    /// <summary>Its section of the settings.</summary>
    public string Section => Part;

    /// <summary>The names and descriptions its rows point at, under their text keys.</summary>
    public IReadOnlyList<Text> Lines
    {
        get
        {
            var package = Texts.Package.With(Title);
            var lines = new List<Text>
            {
                new Text(Key("Package"), package),
                new Text(Key("Name"), Title),
                new Text(Key("Des"), Description),
                new Text(Key("Unpack"), Texts.Unpack.With(package)),
                new Text(Key("Unpacking"), Texts.Unpacking.With(package)),
            };

            foreach (var button in Buttons)
            {
                if (button.IsNap) continue;

                lines.Add(new Text(Key("Relax"), Texts.Relax));
                lines.Add(new Text(Key("Relaxing"), Texts.Relaxing));
            }

            return lines;
        }
    }
}
