using System;
using System.Collections.Generic;
using System.Linq;

namespace CozyCabin.Core;

/// <summary>
/// A piece is saved as the stock piece it copies, so a save still loads after the mod is removed (the game cannot
/// create a furniture whose id it does not know). The furniture's save has a name field the game only uses for the
/// player, so the piece writes a marker there saying which piece it is and which ids it swapped; on load with the
/// mod present those ids turn back. Without the mod the marker is ignored and the player has the stock piece.
/// </summary>
public static class SaveTwin
{
    /// <summary>What every piece's marker starts with.</summary>
    public const string MarkerStart = "CozyCabin.Piece";

    private const char Placed = 'a';
    private const char Packed = 'b';

    /// <summary>The fields of one furniture save the swap reads and writes.</summary>
    public struct Fields
    {
        public int AgentConfigId;
        public bool IsBagFurniture;
        public int BagFurnitureConfigId;
        public string? Name;
    }

    /// <summary>Swaps a piece's ids for its stock twin's and marks them. False when there was nothing of ours to swap.</summary>
    public static bool ToStock(ref Fields save, IReadOnlyList<PieceKind> kinds)
    {
        if (!string.IsNullOrEmpty(save.Name)) return false;

        foreach (var kind in kinds)
        {
            var swapped = "";

            if (save.AgentConfigId == kind.Ids.Furniture)
            {
                save.AgentConfigId = kind.Stock.Furniture;
                swapped += Placed;
            }

            if (save.IsBagFurniture && save.BagFurnitureConfigId == kind.Ids.Furniture)
            {
                save.BagFurnitureConfigId = kind.Stock.Furniture;
                swapped += Packed;
            }

            if (swapped.Length == 0) continue;

            save.Name = kind.SaveMarker + swapped;

            return true;
        }

        return false;
    }

    /// <summary>Turns marked stock ids back into the piece's and clears the marker. False when the save is not a marked piece.</summary>
    public static bool FromStock(ref Fields save, IReadOnlyList<PieceKind> kinds)
    {
        if (save.Name == null) return false;

        foreach (var kind in kinds)
        {
            if (!save.Name.StartsWith(kind.SaveMarker, StringComparison.Ordinal)) continue;

            var swapped = save.Name.Substring(kind.SaveMarker.Length);

            if (swapped.IndexOf(Placed) >= 0 && save.AgentConfigId == kind.Stock.Furniture) save.AgentConfigId = kind.Ids.Furniture;

            if (swapped.IndexOf(Packed) >= 0 && save.IsBagFurniture && save.BagFurnitureConfigId == kind.Stock.Furniture) save.BagFurnitureConfigId = kind.Ids.Furniture;

            save.Name = null;

            return true;
        }

        return false;
    }

    /// <summary>
    /// Leaves a switched-off piece as the stock piece it was saved as: its marker goes, and any id of its still in the
    /// save becomes the stock one. Other pieces are left alone. False when the save holds none of these pieces.
    /// </summary>
    public static bool Retire(ref Fields save, IReadOnlyList<PieceKind> off)
    {
        var changed = false;

        foreach (var kind in off)
        {
            if (save.AgentConfigId == kind.Ids.Furniture)
            {
                save.AgentConfigId = kind.Stock.Furniture;
                changed = true;
            }

            if (save.IsBagFurniture && save.BagFurnitureConfigId == kind.Ids.Furniture)
            {
                save.BagFurnitureConfigId = kind.Stock.Furniture;
                changed = true;
            }

            if (save.Name != null && save.Name.StartsWith(kind.SaveMarker, StringComparison.Ordinal))
            {
                save.Name = null;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>
    /// The pieces a save may turn back into: all but <paramref name="skipped"/>, the ones whose rows could not be added.
    /// Those stay the stock pieces they were saved as, because the game cannot create a furniture it has no row for.
    /// </summary>
    public static IReadOnlyList<PieceKind> Loadable(IReadOnlyList<PieceKind> kinds, IReadOnlyCollection<PieceKind> skipped) =>
        skipped.Count == 0 ? kinds : kinds.Where(kind => !skipped.Contains(kind)).ToList();
}
