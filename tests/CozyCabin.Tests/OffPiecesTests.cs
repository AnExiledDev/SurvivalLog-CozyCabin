using System.Text.RegularExpressions;
using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

// A piece that is switched off must not reach the game in any way, its ids stay taken for when it comes back, and a
// save that still holds one keeps it as the stock piece it copies.
public class OffPiecesTests
{
    /// <summary>Every id a piece writes rows under: its own, its colours' and its buttons'.</summary>
    private static IEnumerable<int> IdsOf(PieceKind kind) =>
        Dyes.Of(kind).Select(dye => Dyes.Ids(kind.Ids, dye)).Prepend(kind.Ids)
            .SelectMany(ids => new[] { ids.Item, ids.Furniture, ids.Recipe, ids.Action, ids.Effect })
            .Concat(kind.Buttons.Select(button => button.Id));

    private static IEnumerable<int> OffIds => PieceRows.Off.SelectMany(IdsOf);

    /// <summary>Every plan the game gets: each piece's own, and one for each of its colours.</summary>
    private static IEnumerable<PiecePlan> GamePlans() =>
        PieceRows.All.SelectMany(kind =>
        {
            var materials = MaterialList.Standard(kind.Defaults.Materials);

            return Dyes.Of(kind).Select(dye => new PiecePlan(Dyes.Rows(kind, dye, materials), Dyes.Lines(kind, dye)))
                .Prepend(PieceRows.Plan(kind, materials, kind.Defaults));
        });

    private static IEnumerable<int> Numbers(object value) => value switch
    {
        int one => new[] { one },
        int[] many => many,
        _ => Array.Empty<int>(),
    };

    [Fact]
    public void TheFurRugIsOff()
    {
        Assert.Contains(PieceRows.FurRug, PieceRows.Off);
        Assert.DoesNotContain(PieceRows.FurRug, PieceRows.All);
        Assert.Empty(PieceRows.All.Intersect(PieceRows.Off));
    }

    // When it comes back it needs its own ids, its text keys and its save marker, so no other piece may use them.
    [Fact]
    public void AnOffPiecesIdsStayTaken()
    {
        var onIds = PieceRows.All.SelectMany(IdsOf).ToHashSet();

        Assert.Empty(OffIds.Where(onIds.Contains));
        Assert.Empty(PieceRows.Off.Select(kind => kind.Part).Intersect(PieceRows.All.Select(kind => kind.Part)));
    }

    [Fact]
    public void NoRowTheGameGetsNamesAnOffPiece()
    {
        var off = OffIds.ToHashSet();

        foreach (var plan in GamePlans())
        foreach (var row in plan.Rows)
        {
            Assert.DoesNotContain(row.Id, off);
            Assert.All(row.Fields, field => Assert.Empty(Numbers(field.Value).Where(off.Contains)));
        }
    }

    [Fact]
    public void NoTextLineTheGameGetsIsAnOffPieces()
    {
        foreach (var plan in GamePlans())
        foreach (var line in plan.Lines)
        foreach (var kind in PieceRows.Off)
        {
            Assert.DoesNotContain(kind.Key(""), line.Key);
            Assert.DoesNotContain(kind.Title.En, line.En);
            Assert.DoesNotContain(kind.Title.Zh, line.Zh);
        }
    }

    // The recipes Uninstall prep takes off the unlocked list are the ones the game has, and the save cleanup takes
    // off the others.
    [Fact]
    public void AnOffPiecesRecipesAreNotAmongTheGamesRecipes()
    {
        var off = Uninstall.RecipesOf(PieceRows.Off).ToList();

        Assert.Contains(PieceRows.FurRug.Ids.Recipe, off);
        Assert.Contains(Dyes.Ids(PieceRows.FurRug.Ids, Dyes.All[7]).Recipe, off);
        Assert.Empty(Uninstall.RecipesOf(PieceRows.All).Intersect(off));
    }

    // A rug placed with 0.1.0 was saved as a stock Yoga Mat with the rug's marker in its name. It loads as that Yoga
    // Mat in the same spot, without the marker, and the second load finds nothing to do.
    [Fact]
    public void APlacedOffPieceLoadsAsTheStockPieceItWasSavedAs()
    {
        var kind = PieceRows.FurRug;
        var save = new SaveTwin.Fields { AgentConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, PieceRows.Off);
        Assert.StartsWith(kind.SaveMarker, save.Name);

        Assert.True(SaveTwin.Retire(ref save, PieceRows.Off));
        Assert.Equal(kind.Stock.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);

        Assert.False(SaveTwin.FromStock(ref save, PieceRows.All));
        Assert.False(SaveTwin.Retire(ref save, PieceRows.Off));
        Assert.Equal(kind.Stock.Furniture, save.AgentConfigId);
    }

    [Fact]
    public void APackedOffPieceLoadsAsThePackedStockPiece()
    {
        var kind = PieceRows.FurRug;
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, PieceRows.Off);

        Assert.True(SaveTwin.Retire(ref save, PieceRows.Off));
        Assert.Equal((7, kind.Stock.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
        Assert.Null(save.Name);
        Assert.False(SaveTwin.Retire(ref save, PieceRows.Off));
    }

    // A save from a game that never saved it as stock still holds the piece's own id.
    [Fact]
    public void AnOffPiecesOwnIdBecomesTheStockOne()
    {
        var kind = PieceRows.FurRug;
        var save = new SaveTwin.Fields { AgentConfigId = kind.Ids.Furniture, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        Assert.True(SaveTwin.Retire(ref save, PieceRows.Off));
        Assert.Equal((kind.Stock.Furniture, kind.Stock.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void ThePiecesThatAreOnAreLeftAlone()
    {
        foreach (var kind in PieceRows.All)
        {
            var save = new SaveTwin.Fields { AgentConfigId = kind.Ids.Furniture };

            SaveTwin.ToStock(ref save, PieceRows.All);

            var saved = save;

            Assert.False(SaveTwin.Retire(ref save, PieceRows.Off));
            Assert.Equal(saved, save);
            Assert.True(SaveTwin.FromStock(ref save, PieceRows.All));
            Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        }

        var yogaMat = new SaveTwin.Fields { AgentConfigId = PieceRows.FurRug.Stock.Furniture };

        Assert.False(SaveTwin.Retire(ref yogaMat, PieceRows.Off));
        Assert.Equal(PieceRows.FurRug.Stock.Furniture, yogaMat.AgentConfigId);
    }

    // Packages, moving-in furniture and purchase records in a save turn into the stock ones, in the same colour.
    [Fact]
    public void AnOffPiecesPackagesAndRecordsBecomeStockOnes()
    {
        var kind = PieceRows.FurRug;
        var ochre = Dyes.All[7];

        Assert.Equal(14052, Uninstall.StockItem(kind.Ids.Item, PieceRows.Off));
        Assert.Equal(Dyes.StockIds(kind, ochre).Item, Uninstall.StockItem(Dyes.Ids(kind.Ids, ochre).Item, PieceRows.Off));
        Assert.Equal(kind.Stock.Furniture, Uninstall.StockFurniture(kind.Ids.Furniture, PieceRows.Off));

        var records = new Dictionary<int, int> { [kind.Ids.Furniture] = 2, [PieceRows.LogSofa.Ids.Furniture] = 1 };

        Assert.Equal(new[] { (kind.Ids.Furniture, kind.Stock.Furniture, 2) }, Uninstall.LedgerMoves(records, PieceRows.Off));
    }

    [Fact]
    public void TheOtherPiecesPackagesAreNotTouched()
    {
        foreach (var kind in PieceRows.All)
        {
            Assert.All(Dyes.Of(kind).Select(dye => Dyes.Ids(kind.Ids, dye)).Prepend(kind.Ids), ids =>
            {
                Assert.Null(Uninstall.StockItem(ids.Item, PieceRows.Off));
                Assert.Null(Uninstall.StockFurniture(ids.Furniture, PieceRows.Off));
            });
        }

        Assert.Null(Uninstall.StockItem(14052, PieceRows.Off));
    }

    // The player reads these, and an off piece is not in the game.
    [Theory]
    [InlineData("README.md")]
    [InlineData("CONFIG.md")]
    [InlineData("NEXUS.md")]
    [InlineData("CHANGELOG.md")]
    public void ThePlayersDocsDoNotNameAnOffPiece(string file)
    {
        var text = File.ReadAllText(Repo.Above(file));

        Assert.DoesNotMatch(new Regex(@"\brugs?\b", RegexOptions.IgnoreCase), text);

        foreach (var kind in PieceRows.Off)
        {
            Assert.DoesNotContain(kind.Title.En, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(kind.Title.Zh, text);
            Assert.DoesNotContain(kind.Part, text);
        }

        Assert.DoesNotContain("\u5730\u6bef", text);
    }
}
