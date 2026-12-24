using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

// The crafting card offers a colour only when a recipe of the plain recipe's materials plus one dye crafts a package of
// the same furniture, so the piece needs those rows, at ids nothing else uses, copied from the stock piece of the same colour.
public class DyesTests
{
    private static readonly PieceKind[] Dyed = PieceRows.All.Where(kind => kind.TakesDye).ToArray();

    public static IEnumerable<object[]> DyedPieces => Dyed.Select(kind => new object[] { kind });

    private static readonly int[] Materials = { 20102, 20104, 20210, 20361 };

    private static Dictionary<string, object> Fields(RowPlan row) => row.Fields.ToDictionary(field => field.Name, field => field.Value);

    [Fact]
    public void EachColourRecipeIsThePlainMaterialsPlusItsOneDye()
    {
        foreach (var kind in Dyed)
        foreach (var dye in Dyes.All)
        {
            var recipe = Fields(Dyes.Rows(kind, dye, Materials).Single(row => row.Table == Table.Recipe));

            Assert.Equal(Materials.Append(dye.Item), (int[])recipe["MaterialList"]);
            Assert.Equal(new[] { Dyes.Ids(kind.Ids, dye).Item }, (int[])recipe["ProductID"]);
        }
    }

    [Fact]
    public void EachColourPackageUnpacksIntoThePlainPieceThroughItsOwnAction()
    {
        foreach (var kind in Dyed)
        foreach (var dye in Dyes.All)
        {
            var ids = Dyes.Ids(kind.Ids, dye);
            var rows = Dyes.Rows(kind, dye, Materials);
            var item = Fields(rows.Single(row => row.Table == Table.Item));
            var action = Fields(rows.Single(row => row.Table == Table.Action));

            Assert.Equal(kind.Ids.Furniture, item["TargetFurnitureID"]);
            Assert.Equal(ids.Action, item["UseAction"]);
            Assert.Equal(ids.Effect, action["EffectConfigID"]);
            Assert.NotEqual(kind.Ids.Action, ids.Action);
        }
    }

    [Fact]
    public void NoTwoRowsShareAnIdAndNoneTakesThePlainPiecesId()
    {
        var plain = Dyed.SelectMany(kind => new[] { (Table.Item, kind.Ids.Item), (Table.Recipe, kind.Ids.Recipe), (Table.Action, kind.Ids.Action), (Table.Effect, kind.Ids.Effect) });
        var dyed = Dyed.SelectMany(kind => Dyes.All.SelectMany(dye => Dyes.Rows(kind, dye, Materials).Select(row => (row.Table, row.Id)))).ToList();

        Assert.Equal(dyed.Count, dyed.Distinct().Count());
        Assert.Empty(dyed.Intersect(plain));
    }

    // From the Data Dump: the coloured Sofa packages are 14174 to 14181, their recipes 1073 to 1080.
    [Fact]
    public void TheRowsAreCopiedFromTheStockPieceOfTheSameColour()
    {
        var sage = Dyes.StockIds(PieceRows.LogSofa, Dyes.All[0]);
        var ochre = Dyes.StockIds(PieceRows.LogSofa, Dyes.All[7]);

        Assert.Equal((14174, 1073), (sage.Item, sage.Recipe));
        Assert.Equal((14181, 1080, 100014181), (ochre.Item, ochre.Recipe, ochre.Action));
        Assert.Equal(20370, Dyes.All[7].Item);
    }

    // It is stone and fire, so there is nothing to dye.
    [Fact]
    public void OnlyTheFireplaceTakesNoDye()
    {
        Assert.Equal(new[] { PieceRows.Fireplace }, PieceRows.All.Except(Dyed));
    }

    [Fact]
    public void APackageIsNamedForItsColour()
    {
        var lines = Dyes.Lines(PieceRows.LogSofa, Dyes.All[3]);

        Assert.Equal("Dusk Blue Log Sofa Package", lines[0].En);
        Assert.Equal("\u66ae\u84dd" + PieceRows.LogSofa.Title.Zh + "\u5305\u88f9", lines[0].Zh);
        Assert.Equal("Unpack Dusk Blue Log Sofa Package", lines[1].En);
        Assert.Equal("\u62c6\u5c01 \u66ae\u84dd" + PieceRows.LogSofa.Title.Zh + "\u5305\u88f9", lines[1].Zh);
    }

    [Fact]
    public void AColourPackageIsFoundFromItsId()
    {
        var ids = Dyes.Ids(PieceRows.LogSofa.Ids, Dyes.All[4]);

        Assert.Equal((PieceRows.LogSofa, Dyes.All[4]), Dyes.OfPackage(ids.Item, PieceRows.All));
        Assert.Null(Dyes.OfPackage(PieceRows.LogSofa.Ids.Item, PieceRows.All));
    }

    [Fact]
    public void UninstallTurnsAColourPackageIntoTheStockPackageOfThatColour()
    {
        Assert.Equal(14174, Uninstall.StockItem(Dyes.Ids(PieceRows.LogSofa.Ids, Dyes.All[0]).Item, PieceRows.All));
        Assert.Equal(14181, Uninstall.StockItem(Dyes.Ids(PieceRows.LogSofa.Ids, Dyes.All[7]).Item, PieceRows.All));
    }

    [Fact]
    public void ADyeInTheMaterialsSettingIsRefused()
    {
        var (materials, problem) = MaterialList.Choose("20102:2, 20366:1", PieceRows.LogSofa, _ => true, _ => null, Array.Empty<(PieceKind, IReadOnlyList<int>, bool)>());

        Assert.NotNull(problem);
        Assert.Equal(MaterialList.Standard(PieceRows.LogSofa.Defaults.Materials), materials);
    }

    [Fact]
    public void TheDefaultMaterialsHoldNoDye()
    {
        foreach (var kind in PieceRows.All) Assert.DoesNotContain(MaterialList.Standard(kind.Defaults.Materials), Dyes.IsDye);
    }

    // The coloured icon is the plain one put through the dye shader: the dyed parts take the colour, and the rest of
    // the picture, and every pixel's transparency, stays as it was.
    [Theory, MemberData(nameof(DyedPieces))]
    public void AColourIconRecoloursOnlyTheDyedParts(PieceKind kind)
    {
        var plain = Png.Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", kind.IconFile)));
        var marks = Png.Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", kind.IconMaskFile)));
        var mask = marks.Rgba;
        var blue = Paint.DyedIcons(plain, marks, new[] { Dyes.All[3].Colour }).Single();
        int changed = 0, painted = 0;

        for (var p = 0; p < plain.Width * plain.Height; p++)
        {
            Assert.Equal(plain.Rgba[p * 4 + 3], blue.Rgba[p * 4 + 3]);

            if (mask[p * 4] == 0)
            {
                Assert.Equal((plain.Rgba[p * 4], plain.Rgba[p * 4 + 1], plain.Rgba[p * 4 + 2]), (blue.Rgba[p * 4], blue.Rgba[p * 4 + 1], blue.Rgba[p * 4 + 2]));

                continue;
            }

            if (mask[p * 4] < 200 || plain.Rgba[p * 4 + 3] == 0) continue;

            painted++;

            // Dusk Blue has more blue than red.
            if (blue.Rgba[p * 4 + 2] > blue.Rgba[p * 4]) changed++;
        }

        Assert.True(painted > 1000, $"only {painted} dyed pixels in the icon");
        Assert.True(changed > painted * 9 / 10, $"{changed} of {painted} dyed pixels turned blue");
    }

    [Fact]
    public void AnEncodedPictureDecodesToTheSamePixels()
    {
        var picture = new Picture(3, 2, Enumerable.Range(0, 24).Select(i => (byte)(i * 10)).ToArray());

        var back = Png.Decode(Png.Encode(picture));

        Assert.Equal((3, 2), (back.Width, back.Height));
        Assert.Equal(picture.Rgba, back.Rgba);
    }
}
