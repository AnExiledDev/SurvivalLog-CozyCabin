using System.Collections.Generic;
using System.Linq;

namespace CozyCabin.Core;

/// <summary>
/// The pieces Floor Plan lets the player put anywhere, by furniture id. Floor Plan finds this class by its name and
/// reads it once after every mod has loaded, so neither mod needs the other. Without Floor Plan nothing reads it.
/// </summary>
public static class FloorPlanPieces
{
    /// <summary>The Fur Rug in every color goes anywhere on the floor. The other pieces keep to their spots.</summary>
    public static IEnumerable<KeyValuePair<int, string>> Pieces()
    {
        var rug = PieceRows.FurRug;

        return Dyes.Of(rug)
            .Select(dye => Dyes.Ids(rug.Ids, dye).Furniture)
            .Prepend(rug.Ids.Furniture)
            .Distinct()
            .Select(id => new KeyValuePair<int, string>(id, "floor"));
    }
}
