using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

// A game without the mod drops what it does not know, so Uninstall prep must turn every piece id into the stock piece's
// and leave everything else alone (the game's furniture most of all).
public class UninstallTests
{
    [Fact]
    public void EachPieceBecomesTheStockPieceItCopies()
    {
        Assert.All(PieceRows.All, kind =>
        {
            Assert.Equal(kind.Stock.Furniture, Uninstall.StockFurniture(kind.Ids.Furniture, PieceRows.All));
            Assert.Equal(kind.Stock.Item, Uninstall.StockItem(kind.Ids.Item, PieceRows.All));
        });
    }

    [Theory]
    [InlineData(65001)]
    [InlineData(20002)]
    [InlineData(14045)]
    [InlineData(0)]
    public void AnythingElseIsLeftAlone(int id)
    {
        Assert.Null(Uninstall.StockItem(id, PieceRows.All));
        Assert.Null(Uninstall.StockFurniture(id, PieceRows.All));
    }

    [Fact]
    public void ThePlainRecipeAndEveryColorsRecipeAreTakenOff()
    {
        var recipes = Uninstall.RecipesOf(PieceRows.All).ToList();

        // Four plain recipes, and eight colours of the three pieces that take dye.
        Assert.Equal(4 + 3 * 8, recipes.Distinct().Count());
        Assert.All(PieceRows.All, kind => Assert.Contains(kind.Ids.Recipe, recipes));
        Assert.Contains(Dyes.Ids(PieceRows.LogSofa.Ids, Dyes.All[7]).Recipe, recipes);
    }

    [Fact]
    public void BoughtPiecesAreRecordedAsStockPieces()
    {
        var ours = PieceRows.LogSofa.Ids.Furniture;
        var records = new Dictionary<int, int> { [20002] = 4, [ours] = 2, [20001] = 1 };

        Assert.Equal(new[] { (ours, 20002, 2) }, Uninstall.LedgerMoves(records, PieceRows.All));
        Assert.Empty(Uninstall.LedgerMoves(new Dictionary<int, int> { [ours] = 0 }, PieceRows.All));
    }
}
