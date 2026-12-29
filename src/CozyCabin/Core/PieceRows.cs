using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace CozyCabin.Core;

public enum Table
{
    Item,
    Furniture,
    Func,
    Electrical,
    Recipe,
    Action,
    Effect,
}

/// <summary>One field to set on a row, by the name the table gives it: an int, a float, a string, a bool or an int[] list.</summary>
public sealed record RowField(string Name, object Value);

/// <summary>A row to add: a copy of the stock row <paramref name="CopyFrom"/> under <paramref name="Id"/>, with these fields changed.</summary>
public sealed record RowPlan(Table Table, int Id, int CopyFrom, IReadOnlyList<RowField> Fields);

/// <summary>A text key the rows point at, and the line written under it in each language.</summary>
public sealed record Text(string Key, FilledPhrase Line)
{
    public Text(string key, Phrase phrase)
        : this(key, phrase.With())
    {
    }

    public string En => Line.En;

    public string Zh => Line.Zh;
}

public sealed record PiecePlan(IReadOnlyList<RowPlan> Rows, IReadOnlyList<Text> Lines);

/// <summary>What the game's tables hold at one id, as far as writing our rows is concerned.</summary>
public enum Slot
{
    Empty,
    Ours,
    Stock,
}

/// <summary>
/// The pieces and the table rows that make them. Each row is a copy of a stock piece's with our fields changed, so
/// a piece installs, moves and comes down like any other.
/// </summary>
public static class PieceRows
{
    /// <summary>The mod's own folder of icons, below WebUI.</summary>
    public const string WebIconFolder = "Res/Mods/CozyCabin";

    /// <summary>
    /// The Production levels a recipe can ask for. A new game starts at 1, and the game never hides a level 1 recipe, so
    /// the lowest is 2.
    /// </summary>
    public const int LowestCraftLevel = 2;
    public const int TopCraftLevel = 5;

    /// <summary>The pre-disaster furniture shops (Config_ShopFurniture).</summary>
    public static readonly IReadOnlyList<int> Shops = new[] { 1, 14, 15, 16 };

    /// <summary>The model states an action sets while someone sits in the rocking chair. The heaters use the same two.</summary>
    public const string RunState = "StateC_Run";
    public const string StopState = "StateA_Stop";

    /// <summary>The electrical row of the stock Heating Stove, a heater that burns fuel.</summary>
    public const int StockBurner = 18;

    /// <summary>The stock Relax and Nap buttons, with the action and effect behind each. All three are sofa buttons.</summary>
    public static readonly (int Func, int Action, int Effect) StockRelax = (206, 106, 106);
    public static readonly (int Func, int Action, int Effect) StockNap = (314, 7, 11);

    private static readonly RowIds Sofa = new(Item: 14045, Furniture: 20002, Recipe: 341, Action: 100014045, Effect: 100014045);
    private const string SofaPrefab = "P_Sofa_009_S1_M03";
    private const int SofaDyedItem = 14174;
    private const int SofaDyedRecipe = 1073;

    // The ids are far above the ones the game uses (1.2.24806: furniture 90291, recipe 1760). The seat buttons stay
    // under 10000: the game runs an action above that on real time, and a rest has to run on game time.
    public static readonly PieceKind Fireplace = new()
    {
        Title = Texts.Fireplace.Name,
        Description = Texts.Fireplace.Description,
        Part = "Fireplace",
        Ids = Numbered(1),
        // The Heating Stove.
        Stock = new RowIds(Item: 14025, Furniture: 65001, Recipe: 417, Action: 100014025, Effect: 100014025),
        StockPrefab = "P_Appliance_00145",
        SpotType = 2,
        BoxPrefab = "P_WoodBox_02",
        BurnerId = 991,
        Glows = true,
        // The Heating Stove gives 1 heat and burns 50. The air conditioner, the strongest stock heater, gives 2.
        Defaults = new PieceSettings("20376:3, 20106:2, 20361:2, 20360:2, 20362:2", CraftLevel: 4, ShopPrice: 160, ShopStock: 1, Heat: 3, BurnRate: 75f),
    };

    public static readonly PieceKind WallHeater = new()
    {
        Title = Texts.WallHeater.Name,
        Description = Texts.WallHeater.Description,
        Part = "WallHeater",
        Ids = Numbered(2),
        // The Electric Heater.
        Stock = new RowIds(Item: 14014, Furniture: 65000, Recipe: 314, Action: 100014014, Effect: 100014014),
        StockPrefab = "P_Hengwen",
        StockDyedItem = 14542,
        StockDyedRecipe = 1441,
        SpotType = 4,
        Glows = true,
        // The Electric Heater gives 1 heat for 8 power.
        Defaults = new PieceSettings("20360:1, 20361:1, 20210:2, 20372:2", CraftLevel: 3, ShopPrice: 40, ShopStock: 2, Heat: 1, PowerUse: 10),
    };

    public static readonly PieceKind RockingChair = new()
    {
        Title = Texts.RockingChair.Name,
        Description = Texts.RockingChair.Description,
        Part = "RockingChair",
        Ids = Numbered(3),
        // The game also has its sofa as furniture 372, for a small spot. That one has no package, so the package is the sofa's.
        Stock = Sofa with { Furniture = 372 },
        StockPrefab = SofaPrefab,
        StockDyedItem = SofaDyedItem,
        StockDyedRecipe = SofaDyedRecipe,
        SpotType = 1,
        Buttons = new[] { new SeatButton(6990, IsNap: false) },
        Rocks = true,
        // The stock Relax takes an hour and gives 3 morale and 10 stamina, once a day.
        Defaults = new PieceSettings("20376:3, 20106:1, 20214:1", CraftLevel: 3, ShopPrice: 50, ShopStock: 1, RelaxMinutes: 60, RelaxMorale: 5, RelaxStamina: 10, RelaxPerDay: 1),
    };

    public static readonly PieceKind LogSofa = new()
    {
        Title = Texts.LogSofa.Name,
        Description = Texts.LogSofa.Description,
        Part = "LogSofa",
        Ids = Numbered(4),
        Stock = Sofa,
        StockPrefab = SofaPrefab,
        StockDyedItem = SofaDyedItem,
        StockDyedRecipe = SofaDyedRecipe,
        SpotType = 2,
        BoxPrefab = "P_WoodBox_02",
        Buttons = new[] { new SeatButton(6991, IsNap: false), new SeatButton(6992, IsNap: true) },
        // The stock Nap gives 6 stamina each half hour.
        Defaults = new PieceSettings("20376:3, 20106:3, 20214:3", CraftLevel: 3, ShopPrice: 80, ShopStock: 1, RelaxMinutes: 60, RelaxMorale: 3, RelaxStamina: 12, RelaxPerDay: 1, NapStamina: 7f),
    };

    public static readonly PieceKind FurRug = new()
    {
        Title = Texts.FurRug.Name,
        Description = Texts.FurRug.Description,
        Part = "FurRug",
        Ids = Numbered(5),
        // The yoga mat, on the sofa's prefab.
        Stock = new RowIds(Item: 14052, Furniture: 70005, Recipe: 348, Action: 100014052, Effect: 100014052),
        StockPrefab = SofaPrefab,
        StockDyedItem = 14590,
        StockDyedRecipe = 1489,
        SpotType = 2,
        BoxPrefab = "P_WoodBox_02",
        IsPlain = true,
        Defaults = new PieceSettings("20214:4, 20003:2", CraftLevel: 2, ShopPrice: 40, ShopStock: 1),
    };

    /// <summary>The pieces in the game. Every row, setting, shop listing, text line, icon and model comes from this list.</summary>
    public static readonly IReadOnlyList<PieceKind> All = new[] { Fireplace, WallHeater, RockingChair, LogSofa, FurRug };

    /// <summary>
    /// The pieces switched off. Nothing of theirs goes into the game, and a save that still holds one turns it into its
    /// stock piece on load. Their ids and seat buttons stay taken, so no other piece may reuse them. To switch a piece
    /// back on, move it to <see cref="All"/> and take its assets out of any Exclude in CozyCabin.csproj.
    /// </summary>
    public static readonly IReadOnlyList<PieceKind> Off = Array.Empty<PieceKind>();

    /// <summary>The piece placed as this furniture, or null for any other. Asked for every piece of furniture, so it makes nothing.</summary>
    public static PieceKind? OfFurniture(int furniture)
    {
        for (var i = 0; i < All.Count; i++)
            if (All[i].Ids.Furniture == furniture) return All[i];

        return null;
    }

    private static RowIds Numbered(int number) => new(991000 + number, 991000 + number, 99100 + number, 100991000 + number, 100991000 + number);

    /// <summary>The key the game files a recipe under: its materials, sorted.</summary>
    public static string MaterialKey(IEnumerable<int> materials) => string.Join(",", materials.OrderBy(id => id));

    /// <param name="materials">The recipe's materials, each id once per piece.</param>
    /// <param name="settings">The numbers, level and price to write.</param>
    /// <param name="givenBack">What taking it down gives back; when left out, the settings' Return percent share of the materials.</param>
    public static PiecePlan Plan(PieceKind kind, IReadOnlyList<int> materials, PieceSettings settings, IReadOnlyList<int>? givenBack = null)
    {
        var ids = kind.Ids;
        var package = kind.Key("Package");
        var name = kind.Key("Name");
        var des = kind.Key("Des");
        var unpack = kind.Key("Unpack");
        var unpacking = kind.Key("Unpacking");

        var lines = kind.Lines;

        string Zh(string key) => lines.First(line => line.Key == key).Zh;

        var rows = new List<RowPlan>
        {
            new RowPlan(Table.Recipe, ids.Recipe, kind.Stock.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", package),
                new RowField("ShopName_Local", Zh(package)),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", materials.ToArray()),
                new RowField("perfect_item_id", materials.ToArray()),
                // The Production level that shows it at the workbench and lets it be crafted.
                new RowField("show_level", settings.CraftLevel),
                new RowField("craft_level", settings.CraftLevel),
            }),
            new RowPlan(Table.Item, ids.Item, kind.Stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", package),
                new RowField("ItemName_Local", Zh(package)),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Action, ids.Action, kind.Stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", unpack),
                new RowField("Name_Local", Zh(unpack)),
                new RowField("NameDoing", unpacking),
                new RowField("NameDoing_Local", Zh(unpacking)),
                new RowField("EffectConfigID", ids.Effect),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Effect, ids.Effect, kind.Stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
        };

        var furniture = new List<RowField>
        {
            new RowField("ID", ids.Furniture),
            new RowField("Name", name),
            new RowField("Name_Local", Zh(name)),
            new RowField("Des", des),
            new RowField("Des_Local", Zh(des)),
            new RowField("ResName", kind.ResName),
            new RowField("BagResName", kind.BoxPrefab),
            new RowField("ICON", kind.WebIcon),
            new RowField("SlotType", kind.SpotType),
            new RowField("FurniturePrice", settings.ShopPrice),
            // What taking it down gives back. The copied row would give the stock piece's parts.
            new RowField("RemoveGet", (givenBack ?? MaterialList.GivenBack(materials, settings.ReturnPercent)).ToArray()),
        };

        if (kind.Glows) furniture.Add(new RowField("HeatOutput", settings.Heat));

        if (kind.UsesPower) furniture.Add(new RowField("PowerCost", settings.PowerUse));

        if (kind.BurnsFuel)
        {
            furniture.Add(new RowField("ElectricalFurnitureID", kind.BurnerId));
            rows.Add(new RowPlan(Table.Electrical, kind.BurnerId, StockBurner, new[]
            {
                new RowField("ID", kind.BurnerId),
                new RowField("FuelRate", settings.BurnRate),
            }));
        }

        if (kind.Buttons.Count > 0) furniture.Add(new RowField("FurnitureFunc", kind.Buttons.Select(button => button.Id).ToArray()));
        else if (kind.IsPlain) furniture.Add(new RowField("FurnitureFunc", Array.Empty<int>()));

        foreach (var button in kind.Buttons)
            rows.AddRange(button.IsNap ? Nap(button.Id, settings) : Relax(kind, button.Id, settings));

        // Last, so the rows it points at are there before it is.
        rows.Add(new RowPlan(Table.Furniture, ids.Furniture, kind.Stock.Furniture, furniture));

        return new PiecePlan(rows, lines);
    }

    private static IEnumerable<RowPlan> Nap(int id, PieceSettings settings)
    {
        yield return new RowPlan(Table.Func, id, StockNap.Func, new[] { new RowField("ID", id), new RowField("ActionIds", new[] { id }) });
        yield return new RowPlan(Table.Action, id, StockNap.Action, new[] { new RowField("ID", id), new RowField("EffectConfigID", id) });
        yield return new RowPlan(Table.Effect, id, StockNap.Effect, new[] { new RowField("ID", id), new RowField("FloatValue0", settings.NapStamina) });
    }

    private static IEnumerable<RowPlan> Relax(PieceKind kind, int id, PieceSettings settings)
    {
        var relax = new Text(kind.Key("Relax"), Texts.Relax);
        var relaxing = new Text(kind.Key("Relaxing"), Texts.Relaxing);

        yield return new RowPlan(Table.Func, id, StockRelax.Func, new[]
        {
            new RowField("ID", id),
            new RowField("BtnName", relax.Key),
            new RowField("BtnName_Local", relax.Zh),
            // The stock button is for reading and takes a sheet of paper. Ours takes nothing.
            new RowField("BtnTips", ""),
            new RowField("BtnTips_Local", ""),
            new RowField("ConditionSetId", 0),
            new RowField("RewardSetId", 0),
            new RowField("DailyMax", settings.RelaxPerDay),
            new RowField("ActionIds", new[] { id }),
            new RowField("PreviewAttrDelta", Preview(settings)),
        });

        var action = new List<RowField>
        {
            new RowField("ID", id),
            new RowField("Name", relax.Key),
            new RowField("Name_Local", relax.Zh),
            new RowField("NameDoing", relaxing.Key),
            new RowField("NameDoing_Local", relaxing.Zh),
            new RowField("During", settings.RelaxMinutes * 60f),
            new RowField("EffectConfigID", id),
        };

        if (kind.Rocks)
        {
            action.Add(new RowField("StartSetState", RunState));
            action.Add(new RowField("EndSetState", StopState));
        }

        yield return new RowPlan(Table.Action, id, StockRelax.Action, action);
        yield return new RowPlan(Table.Effect, id, StockRelax.Effect, new[]
        {
            new RowField("ID", id),
            // The stock effect also raises the morale limit for good.
            new RowField("ItemEndBuff02", 0),
            new RowField("ItemMoraleEnd", (float)settings.RelaxMorale),
            new RowField("ItemStaminaEnd", (float)settings.RelaxStamina),
        });
    }

    /// <summary>What the button's card says a rest gives, the way the game writes it: "Morale:+5;Stamina:+10".</summary>
    private static string Preview(PieceSettings settings)
    {
        var parts = new List<string>();

        if (settings.RelaxMorale > 0) parts.Add($"Morale:+{settings.RelaxMorale}");

        if (settings.RelaxStamina > 0) parts.Add($"Stamina:+{settings.RelaxStamina}");

        return string.Join(";", parts);
    }

    /// <summary>
    /// Why the plan cannot be written, or nothing if it can. Writing is all or nothing: a piece missing its recipe
    /// or its buttons is worse than no piece, and a row of the game's at one of our ids must never be replaced.
    /// </summary>
    /// <param name="recipeUsing">The id of another recipe made of these materials in any order, or null.</param>
    public static List<string> Problems(PiecePlan plan, Func<Table, int, Slot> slotAt, Func<IReadOnlyList<int>, int?> recipeUsing)
    {
        var problems = new List<string>();

        foreach (var row in plan.Rows)
        {
            if (slotAt(row.Table, row.CopyFrom) == Slot.Empty) problems.Add($"{row.Table} {row.CopyFrom}, the row to copy, is missing");

            if (slotAt(row.Table, row.Id) == Slot.Stock) problems.Add($"{row.Table} {row.Id} is already used by the game");

            if (row.Fields.FirstOrDefault(field => field.Name == "MaterialList")?.Value is int[] materials && recipeUsing(materials) is int other)
                problems.Add($"Recipe {other} already uses the same materials, so only one of the two could be crafted");
        }

        return problems;
    }
}
