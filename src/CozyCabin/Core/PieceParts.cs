using System.Collections.Generic;
using System.Numerics;

namespace CozyCabin.Core;

/// <summary>Names in the model files that the code looks for.</summary>
public static class PieceParts
{
    /// <summary>The part of the rocking chair that rocks, which is the whole chair.</summary>
    public const string Rock = "Rock";

    /// <summary>The one material every model uses.</summary>
    public const string Painted = "Painted";

    /// <summary>The parts a model file keeps apart from the body, with the axis each turns about.</summary>
    public static readonly IReadOnlyDictionary<string, Vector3> Movers = new Dictionary<string, Vector3> { [Rock] = Vector3.UnitX };
}
