using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

public class SaveTwinTests
{
    private static readonly IReadOnlyList<PieceKind> Kinds = PieceRows.All;

    private static SaveTwin.Fields Placed(PieceKind kind) => new() { AgentConfigId = kind.Ids.Furniture };

    // Without the mod the game must find an id it knows, or the save does not load.
    [Fact]
    public void APlacedPieceIsSavedAsAStockSofaAndComesBackAsItself()
    {
        var kind = PieceRows.LogSofa;
        var save = Placed(kind);

        Assert.True(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(20002, save.AgentConfigId);
        Assert.StartsWith(SaveTwin.MarkerStart, save.Name);

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Fact]
    public void APackedPieceSwapsItsPackedIdToo()
    {
        var kind = PieceRows.LogSofa;
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal((7, 20002), (save.AgentConfigId, save.BagFurnitureConfigId));

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((7, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    // A real Sofa has no marker, so loading must never turn it into one of ours.
    [Fact]
    public void ARealSofaStaysOne()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 20002 };

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.False(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(20002, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // Only the ids the marker names turn back: a marked packed id never changes the placed one.
    [Fact]
    public void OnlyTheIdsTheMarkerNamesAreTurnedBack()
    {
        var kind = PieceRows.LogSofa;
        var save = new SaveTwin.Fields { AgentConfigId = 20002, IsBagFurniture = true, BagFurnitureConfigId = 20002, Name = kind.SaveMarker + "b" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((20002, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));

        save = new SaveTwin.Fields { AgentConfigId = 20002, IsBagFurniture = true, BagFurnitureConfigId = 20002, Name = kind.SaveMarker + "a" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((kind.Ids.Furniture, 20002), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void ASaveThatAlreadyHasANameIsLeftAlone()
    {
        var save = Placed(PieceRows.LogSofa);

        save.Name = "Kitchen";

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal((PieceRows.LogSofa.Ids.Furniture, "Kitchen"), (save.AgentConfigId, save.Name));
    }

    [Fact]
    public void OtherFurnitureIsNotTouched()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 20001, Name = "Kitchen" };

        Assert.False(SaveTwin.FromStock(ref save, Kinds));

        save.Name = null;

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(20001, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // A piece whose rows could not be added has no furniture row, and a save holding its id would not load.
    [Fact]
    public void APieceTheGameHasNoRowsForLoadsAsAStockSofa()
    {
        var skipped = PieceRows.LogSofa;
        var save = Placed(skipped);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.False(SaveTwin.FromStock(ref save, SaveTwin.Loadable(Kinds, new[] { skipped })));
        Assert.Equal(20002, save.AgentConfigId);
    }
}
