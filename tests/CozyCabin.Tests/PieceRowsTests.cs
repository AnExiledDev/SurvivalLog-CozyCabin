using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

public class PieceRowsTests
{
    private static readonly PieceKind Piece = PieceRows.LogSofa;

    public static IEnumerable<object[]> Pieces => PieceRows.All.Select(kind => new object[] { kind });

    private static PiecePlan Plan(PieceSettings? settings = null) => PlanOf(Piece, settings);

    private static PiecePlan PlanOf(PieceKind kind, PieceSettings? settings = null) => PieceRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), settings ?? kind.Defaults);

    private static RowPlan Row(PiecePlan plan, Table table) => plan.Rows.First(row => row.Table == table);

    private static object Field(PiecePlan plan, Table table, string name) => FieldOf(Row(plan, table), name);

    private static object FieldOf(RowPlan row, string name) => row.Fields.Single(field => field.Name == name).Value;

    private static RowPlan RowAt(PiecePlan plan, Table table, int id) => plan.Rows.Single(row => row.Table == table && row.Id == id);

    // The game follows recipe -> package -> unpack action -> effect, and package -> furniture. One wrong link makes a
    // recipe that crafts a stock sofa.
    [Theory, MemberData(nameof(Pieces))]
    public void EveryLinkPointsAtThePiecesOwnRows(PieceKind kind)
    {
        var plan = PlanOf(kind);
        var ids = kind.Ids;

        Assert.Equal(new[] { ids.Item }, (int[])FieldOf(RowAt(plan, Table.Recipe, ids.Recipe), "ProductID"));
        Assert.Equal(ids.Furniture, FieldOf(RowAt(plan, Table.Item, ids.Item), "TargetFurnitureID"));
        Assert.Equal(ids.Action, FieldOf(RowAt(plan, Table.Item, ids.Item), "UseAction"));
        Assert.Equal(ids.Effect, FieldOf(RowAt(plan, Table.Action, ids.Action), "EffectConfigID"));
        Assert.Equal(ids.Furniture, Row(plan, Table.Furniture).Id);
    }

    // Each button is a row of its own, which runs an action, which gives an effect.
    [Theory, MemberData(nameof(Pieces))]
    public void EveryButtonRunsItsOwnActionAndEffect(PieceKind kind)
    {
        var plan = PlanOf(kind);
        var furniture = Row(plan, Table.Furniture);

        if (kind.Buttons.Count == 0)
        {
            // The rug is copied from the Yoga Mat and must not keep its yoga button.
            if (kind.IsPlain) Assert.Empty((int[])FieldOf(furniture, "FurnitureFunc"));
            else Assert.DoesNotContain(furniture.Fields, field => field.Name == "FurnitureFunc");

            return;
        }

        Assert.Equal(kind.Buttons.Select(button => button.Id), (int[])FieldOf(furniture, "FurnitureFunc"));

        foreach (var button in kind.Buttons)
        {
            var action = Assert.Single((int[])FieldOf(RowAt(plan, Table.Func, button.Id), "ActionIds"));

            Assert.Contains(plan.Rows, row => row.Table == Table.Effect && row.Id == (int)FieldOf(RowAt(plan, Table.Action, action), "EffectConfigID"));
        }
    }

    [Theory, MemberData(nameof(Pieces))]
    public void EachRowSetsItsOwnIdAndCopiesAnother(PieceKind kind)
    {
        Assert.All(PlanOf(kind).Rows, row =>
        {
            Assert.Equal(row.Id, FieldOf(row, "ID"));
            Assert.NotEqual(row.CopyFrom, row.Id);
        });
    }

    [Fact]
    public void TheFurRugIsInTheGameAndNobodyCanSleepOnIt()
    {
        var rug = Assert.Single(PieceRows.All, kind => kind.Part == "FurRug");
        var plan = PlanOf(rug);

        Assert.Empty((int[])FieldOf(Row(plan, Table.Furniture), "FurnitureFunc"));
        Assert.DoesNotContain(plan.Rows, row => row.CopyFrom == PieceRows.StockNap.Func && row.Table == Table.Func);
        Assert.DoesNotContain("nap", rug.Description.En, System.StringComparison.OrdinalIgnoreCase);
    }

    // From the Data Dump: 2 is a medium floor spot, 4 a wall spot and 1 a small one.
    [Fact]
    public void EachPieceTakesItsOwnKindOfSpot()
    {
        Assert.Equal(new[] { 2, 4, 1, 2, 2 }, PieceRows.All.Select(kind => (int)Field(PlanOf(kind), Table.Furniture, "SlotType")));
    }

    // The fireplace runs on fuel and the wall heater on power, and neither uses the other.
    [Fact]
    public void TheHeatersNumbersGoIntoTheRowsTheGameReads()
    {
        var fire = PlanOf(PieceRows.Fireplace, PieceRows.Fireplace.Defaults with { Heat = 5, BurnRate = 33f });
        var wall = PlanOf(PieceRows.WallHeater, PieceRows.WallHeater.Defaults with { Heat = 4, PowerUse = 21 });

        Assert.Equal(5, Field(fire, Table.Furniture, "HeatOutput"));
        Assert.Equal(33f, Field(fire, Table.Electrical, "FuelRate"));
        Assert.Equal(Row(fire, Table.Electrical).Id, Field(fire, Table.Furniture, "ElectricalFurnitureID"));
        Assert.DoesNotContain(Row(fire, Table.Furniture).Fields, field => field.Name == "PowerCost");

        Assert.Equal((4, 21), ((int)Field(wall, Table.Furniture, "HeatOutput"), (int)Field(wall, Table.Furniture, "PowerCost")));
        Assert.DoesNotContain(wall.Rows, row => row.Table == Table.Electrical);
    }

    // A row copied from a heater keeps its heat unless 0 is written over it.
    [Fact]
    public void AHeatOfNoneIsWrittenToo()
    {
        Assert.Equal(0, Field(PlanOf(PieceRows.Fireplace, PieceRows.Fireplace.Defaults with { Heat = 0 }), Table.Furniture, "HeatOutput"));
    }

    [Fact]
    public void TheRestNumbersGoIntoTheButtonsTheyBelongTo()
    {
        var plan = Plan(Piece.Defaults with { RelaxMinutes = 45, RelaxMorale = 8, RelaxStamina = 9, RelaxPerDay = 3, NapStamina = 11f });
        var relax = Piece.Buttons.Single(button => !button.IsNap).Id;
        var nap = Piece.Buttons.Single(button => button.IsNap).Id;

        Assert.Equal(3, FieldOf(RowAt(plan, Table.Func, relax), "DailyMax"));
        Assert.Equal("Morale:+8;Stamina:+9", FieldOf(RowAt(plan, Table.Func, relax), "PreviewAttrDelta"));
        Assert.Equal(2700f, FieldOf(RowAt(plan, Table.Action, relax), "During"));
        Assert.Equal((8f, 9f), ((float)FieldOf(RowAt(plan, Table.Effect, relax), "ItemMoraleEnd"), (float)FieldOf(RowAt(plan, Table.Effect, relax), "ItemStaminaEnd")));
        Assert.Equal(11f, FieldOf(RowAt(plan, Table.Effect, nap), "FloatValue0"));
    }

    // The chair's model is told it is running for as long as someone sits, which is what rocks it. The sofa must stay still.
    [Fact]
    public void OnlyTheRockingChairStartsAndStopsWithItsRest()
    {
        var chair = RowAt(PlanOf(PieceRows.RockingChair), Table.Action, PieceRows.RockingChair.Buttons[0].Id);
        var sofa = RowAt(Plan(), Table.Action, Piece.Buttons[0].Id);

        Assert.Equal((PieceRows.RunState, PieceRows.StopState), ((string)FieldOf(chair, "StartSetState"), (string)FieldOf(chair, "EndSetState")));
        Assert.DoesNotContain(sofa.Fields, field => field.Name is "StartSetState" or "EndSetState");
    }

    [Fact]
    public void TheLevelAndPriceGoIntoTheRows()
    {
        var plan = Plan(Piece.Defaults with { CraftLevel = 3, ShopPrice = 75 });

        Assert.Equal((3, 3), ((int)Field(plan, Table.Recipe, "show_level"), (int)Field(plan, Table.Recipe, "craft_level")));
        Assert.Equal(75, Field(plan, Table.Furniture, "FurniturePrice"));
    }

    // The strongest stock heater gives 2, and the fireplace has to be worth its bigger spot.
    [Fact]
    public void TheDefaultsAreAsDesigned()
    {
        Assert.Equal(new PieceSettings("20376:3, 20106:2, 20361:2, 20360:2, 20362:2", 4, 160, 1, Heat: 3, BurnRate: 75f), PieceRows.Fireplace.Defaults);
        Assert.Equal((1, 10), (PieceRows.WallHeater.Defaults.Heat, PieceRows.WallHeater.Defaults.PowerUse));
        Assert.All(PieceRows.All, kind => Assert.InRange(kind.Defaults.CraftLevel, PieceRows.LowestCraftLevel, PieceRows.TopCraftLevel));
    }

    [Fact]
    public void TheMaterialsAreTheOnesGiven()
    {
        var plan = PieceRows.Plan(Piece, new[] { 20102, 20104, 20104 }, Piece.Defaults);

        Assert.Equal(new[] { 20102, 20104, 20104 }, (int[])Field(plan, Table.Recipe, "MaterialList"));
        Assert.Equal(new[] { 20102, 20104, 20104 }, (int[])Field(plan, Table.Recipe, "perfect_item_id"));
    }

    // Two recipes with one key are filed as one, and only one of them shows at the workbench.
    [Fact]
    public void NoTwoPiecesTakeTheSameMaterials()
    {
        Assert.Equal(PieceRows.All.Count, PieceRows.All.Select(kind => PieceRows.MaterialKey(MaterialList.Standard(kind.Defaults.Materials))).Distinct().Count());
    }

    [Fact]
    public void NoTwoPiecesShareAnIdInAnyTable()
    {
        var rows = PieceRows.All.SelectMany(kind => PieceRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults).Rows).Select(row => (row.Table, row.Id)).ToList();

        Assert.Equal(rows.Count, rows.Distinct().Count());
    }

    [Fact]
    public void APieceIsFoundByItsFurnitureAndTheGamesAreNot()
    {
        Assert.All(PieceRows.All, kind => Assert.Same(kind, PieceRows.OfFurniture(kind.Ids.Furniture)));
        Assert.All(PieceRows.All, kind => Assert.Null(PieceRows.OfFurniture(kind.Stock.Furniture)));
    }

    // GetLocalTxt shows the key itself when it is missing, and the _Local fields hold the Chinese text directly.
    [Theory, MemberData(nameof(Pieces))]
    public void EveryTextKeyHasEnglishAndChineseAndEachLocalFieldMatchesItsKey(PieceKind kind)
    {
        var plan = PlanOf(kind);
        var texts = plan.Lines.ToDictionary(text => text.Key);

        foreach (var row in plan.Rows)
        {
            foreach (var field in row.Fields.Where(field => field.Name.EndsWith("_Local")))
            {
                var key = (string)row.Fields.Single(other => other.Name == field.Name[..^"_Local".Length]).Value;

                if (key == "") continue;

                Assert.True(texts.ContainsKey(key), $"{row.Table}.{field.Name}: no text for {key}");
                Assert.Equal(texts[key].Zh, field.Value);
            }
        }

        Assert.All(plan.Lines, text =>
        {
            Assert.False(string.IsNullOrWhiteSpace(text.En));
            Assert.False(string.IsNullOrWhiteSpace(text.Zh));
        });
    }

    [Fact]
    public void NoTextKeyIsUsedTwice()
    {
        var keys = PieceRows.All.SelectMany(kind => kind.Lines).Select(text => text.Key).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public void TheFurnitureThePackageAndTheUnpackActionShowOneIcon()
    {
        var plan = Plan();

        Assert.StartsWith("../../Res/", Piece.WebIcon);
        Assert.Equal(Piece.WebIcon, Field(plan, Table.Furniture, "ICON"));
        Assert.Equal(Piece.WebIcon, Field(plan, Table.Item, "WebIcon"));
        Assert.Equal(Piece.WebIcon, FieldOf(RowAt(plan, Table.Action, Piece.Ids.Action), "WebIcon"));
    }

    [Theory, MemberData(nameof(Pieces))]
    public void AGameWithAllTheRowsToCopyHasNoProblems(PieceKind kind)
    {
        Assert.Empty(PieceRows.Problems(PlanOf(kind), (table, id) => IsStock(kind, table, id) ? Slot.Stock : Slot.Empty, NoOtherRecipe));
    }

    [Fact]
    public void RowsWeWroteEarlierCanBeWrittenAgain()
    {
        Assert.Empty(PieceRows.Problems(Plan(), (table, id) => IsStock(Piece, table, id) ? Slot.Stock : Slot.Ours, NoOtherRecipe));
    }

    [Fact]
    public void AGameRowAtOneOfOurIdsStopsTheWholePiece()
    {
        var problems = PieceRows.Problems(Plan(), (table, id) => IsStock(Piece, table, id) || (table == Table.Recipe && id == Piece.Ids.Recipe) ? Slot.Stock : Slot.Empty, NoOtherRecipe);

        Assert.Equal(new[] { $"Recipe {Piece.Ids.Recipe} is already used by the game" }, problems);
    }

    [Fact]
    public void AMissingRowToCopyIsReported()
    {
        var problems = PieceRows.Problems(Plan(), (table, id) => IsStock(Piece, table, id) && table != Table.Recipe ? Slot.Stock : Slot.Empty, NoOtherRecipe);

        Assert.Equal(new[] { "Recipe 341, the row to copy, is missing" }, problems);
    }

    [Fact]
    public void AnotherRecipeWithTheSameMaterialsStopsTheWholePiece()
    {
        var ours = PieceRows.MaterialKey(MaterialList.Standard(Piece.Defaults.Materials));
        var problems = PieceRows.Problems(Plan(), (table, id) => IsStock(Piece, table, id) ? Slot.Stock : Slot.Empty, materials => PieceRows.MaterialKey(materials) == ours ? 555 : null);

        Assert.Equal(new[] { "Recipe 555 already uses the same materials, so only one of the two could be crafted" }, problems);
    }

    // Taking a piece down gives back about half of what it was made from, so a stock piece's parts never come out of ours.
    [Fact]
    public void TakingAPieceDownGivesBackHalfOfItsOwnMaterials()
    {
        var plan = PieceRows.Plan(Piece, new[] { 20102, 20102, 20102, 20104, 20210, 20210 }, Piece.Defaults);

        Assert.Equal(new[] { 20102, 20102, 20210 }, (int[])Field(plan, Table.Furniture, "RemoveGet"));
    }

    [Fact]
    public void TakingAPieceDownGivesBackWhatItIsHandedOrTheSetShare()
    {
        var materials = new[] { 20102, 20102, 20102, 20104, 20210, 20210 };
        var all = PieceRows.Plan(Piece, materials, Piece.Defaults with { ReturnPercent = 100 });
        var listed = PieceRows.Plan(Piece, materials, Piece.Defaults, new[] { 20312, 20312 });

        Assert.Equal(materials, (int[])Field(all, Table.Furniture, "RemoveGet"));
        Assert.Equal(new[] { 20312, 20312 }, (int[])Field(listed, Table.Furniture, "RemoveGet"));
    }

    [Fact]
    public void MaterialKeyIgnoresOrderButNotCount()
    {
        Assert.Equal(PieceRows.MaterialKey(new[] { 3, 1, 2, 1 }), PieceRows.MaterialKey(new[] { 1, 1, 2, 3 }));
        Assert.NotEqual(PieceRows.MaterialKey(new[] { 1, 2 }), PieceRows.MaterialKey(new[] { 1, 2, 2 }));
    }

    private static int? NoOtherRecipe(IReadOnlyList<int> materials) => null;

    private static bool IsStock(PieceKind kind, Table table, int id) => PlanOf(kind).Rows.Any(row => row.Table == table && row.CopyFrom == id);
}
