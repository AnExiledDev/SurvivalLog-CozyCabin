using System.Reflection;
using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

// Floor Plan finds the class by name and reads ids and surfaces from it, so its name and shape must not change.
public class FloorPlanPiecesTests
{
    [Fact]
    public void Floor_Plan_can_find_the_list_by_name()
    {
        var type = Assert.Single(typeof(PieceRows).Assembly.GetTypes(), type => type.Name == "FloorPlanPieces");
        var pieces = type.GetMethod("Pieces", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes);

        Assert.True(type.IsPublic && type.IsAbstract && type.IsSealed);
        Assert.NotNull(pieces);
        Assert.True(typeof(IEnumerable<KeyValuePair<int, string>>).IsAssignableFrom(pieces.ReturnType));
    }

    [Fact]
    public void The_rug_in_every_color_goes_anywhere_on_the_floor_and_nothing_else_does()
    {
        var written = Dyes.Of(PieceRows.FurRug)
            .SelectMany(dye => Dyes.Rows(PieceRows.FurRug, dye, MaterialList.Standard(PieceRows.FurRug.Defaults.Materials)))
            .Concat(PieceRows.Plan(PieceRows.FurRug, MaterialList.Standard(PieceRows.FurRug.Defaults.Materials), PieceRows.FurRug.Defaults).Rows)
            .Where(row => row.Table == Table.Furniture)
            .Select(row => row.Id)
            .Distinct()
            .OrderBy(id => id);
        var marked = FloorPlanPieces.Pieces().ToList();

        Assert.Equal(written, marked.Select(piece => piece.Key).OrderBy(id => id));
        Assert.All(marked, piece => Assert.Equal("floor", piece.Value));
    }
}
