using System.IO.Compression;
using System.Numerics;
using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

public class ModelFileTests
{
    private static byte[] Asset(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", name));

    private static readonly Dictionary<PieceKind, Model> Models = PieceRows.All.ToDictionary(kind => kind, kind => Glb.Read(Asset(kind.ModelFile), PieceParts.Movers));

    public static IEnumerable<object[]> Pieces => PieceRows.All.Select(kind => new object[] { kind });

    // The mod rocks this part by name, so a renamed one would stop the chair without a word.
    [Fact]
    public void OnlyTheRockingChairHasAPartThatRocks()
    {
        Assert.All(PieceRows.All, kind => Assert.Equal(kind.Rocks, Models[kind].Parts.Any(part => part.Name == PieceParts.Rock && part.Meshes.Count > 0)));
    }

    // Every mesh gets the one painted material, so a second one in the file would lose its look.
    [Theory, MemberData(nameof(Pieces))]
    public void TheModelHasOneMaterial(PieceKind kind)
    {
        Assert.Equal(new[] { PieceParts.Painted }, Models[kind].Parts.SelectMany(part => part.Meshes).Select(mesh => Models[kind].Materials[mesh.Material].Name).Distinct());
    }

    // A medium spot is about 2 by 1.3 metres and a small one about 1 by 1.
    [Theory, MemberData(nameof(Pieces))]
    public void ThePieceFitsItsSpotAndStandsInTheMiddleOfIt(PieceKind kind)
    {
        var (min, max) = Models[kind].Bounds();
        var size = max - min;

        Assert.InRange(size.X, 0.5f, kind.SpotType == 2 ? 2.05f : 1.15f);
        Assert.InRange(Math.Abs(min.X + max.X) / 2f, 0f, 0.05f);

        if (kind.IsOnWall)
        {
            // Its back is on the wall and it reaches into the room.
            Assert.InRange(max.Z, -0.01f, 0.01f);
            Assert.InRange(min.Z, -0.3f, -0.05f);

            return;
        }

        Assert.InRange(min.Y, -0.01f, 0.01f);
        Assert.InRange(size.Z, 0.5f, 1.3f);
        Assert.InRange(Math.Abs(min.Z + max.Z) / 2f, 0f, 0.1f);
    }

    [Theory, MemberData(nameof(Pieces))]
    public void EveryMeshIsWholeAndPointsAtARealMaterial(PieceKind kind)
    {
        var model = Models[kind];

        Assert.InRange(model.TriangleCount, 5000, 30000);

        foreach (var mesh in model.Parts.SelectMany(p => p.Meshes))
        {
            Assert.InRange(mesh.Material, 0, model.Materials.Count - 1);
            Assert.Equal(mesh.Positions.Length, mesh.Normals.Length);
            Assert.Equal(mesh.Positions.Length, mesh.Uvs.Length);
            Assert.Equal(0, mesh.Triangles.Length % 3);
            Assert.All(mesh.Triangles, index => Assert.InRange(index, 0, mesh.Positions.Length - 1));
        }
    }

    // A picture that is missing stops the whole model, and the piece would look like stock furniture.
    [Theory, MemberData(nameof(Pieces))]
    public void EveryPictureTheModelNeedsIsThere(PieceKind kind)
    {
        var needed = new List<string> { "D", "M", "N" };

        if (kind.Glows) needed.Add("E");

        if (kind.TakesDye) needed.AddRange(new[] { "dyed_D", "dye_mask" });

        Assert.All(needed, picture => Assert.Equal(new byte[] { 0xFF, 0xD8 }, Asset(kind.Picture(picture))[..2]));
    }

    // The game's icons are 512 by 512, and the picture has to end before the edge or the piece looks cut off.
    [Theory, MemberData(nameof(Pieces))]
    public void TheIconIsFullSizeAndNothingIsCutOff(PieceKind kind)
    {
        var icon = Png.Decode(Asset(kind.IconFile));

        Assert.Equal((512, 512), (icon.Width, icon.Height));

        if (kind.TakesDye) Assert.Equal((512, 512), (Png.Decode(Asset(kind.IconMaskFile)).Width, Png.Decode(Asset(kind.IconMaskFile)).Height));

        for (var i = 0; i < 512; i++)
            Assert.All(new[] { i, 511 * 512 + i, i * 512, i * 512 + 511 }, p => Assert.Equal(0, icon.Rgba[p * 4 + 3]));
    }

    // Unity's axes mirror glTF's left to right, so a point on glTF's +X lands on Unity's -X.
    [Fact]
    public void ModelSpaceIsMirroredIntoUnitysHandedness()
    {
        Assert.Equal(new Vector3(-1, 2, 3), Glb.ToUnity(new Vector3(1, 2, 3)));
    }

    [Fact]
    public void ANonGlbFileIsRefused()
    {
        Assert.Throws<FormatException>(() => Glb.Read(new byte[40], PieceParts.Movers));
    }

    // A 3x2 picture whose rows use filters 1 (left), 2 (up), so the decoder must undo each against the right neighbour.
    [Fact]
    public void FilteredRowsDecodeToTheOriginalPixels()
    {
        var expected = new byte[]
        {
            10, 20, 30, 255, 15, 25, 35, 255, 20, 30, 40, 128,
            11, 21, 31, 255, 16, 26, 36, 254, 25, 35, 45, 120,
        };
        var raw = new List<byte> { 1 };

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[x] - (x >= 4 ? expected[x - 4] : 0)));

        raw.Add(2);

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[12 + x] - expected[x]));

        var picture = Png.Decode(MakePng(3, 2, raw.ToArray()));

        Assert.Equal(expected, picture.Rgba);
    }

    [Fact]
    public void AnInterlacedPngIsRefused()
    {
        var png = MakePng(1, 1, new byte[] { 0, 1, 2, 3, 4 }, interlace: 1);

        Assert.Throws<FormatException>(() => Png.Decode(png));
    }

    private static byte[] MakePng(int width, int height, byte[] filteredRows, byte interlace = 0)
    {
        using var file = new MemoryStream();

        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        var header = new byte[13];

        BigEndian(header, 0, width);
        BigEndian(header, 4, height);
        header[8] = 8;
        header[9] = 6;
        header[12] = interlace;
        Chunk(file, "IHDR", header);

        using (var data = new MemoryStream())
        {
            using (var zlib = new ZLibStream(data, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(filteredRows);

            Chunk(file, "IDAT", data.ToArray());
        }

        Chunk(file, "IEND", Array.Empty<byte>());

        return file.ToArray();
    }

    // The decoder does not check chunk CRCs, so these are left zero.
    private static void Chunk(Stream file, string type, byte[] data)
    {
        var length = new byte[4];

        BigEndian(length, 0, data.Length);
        file.Write(length);
        file.Write(System.Text.Encoding.ASCII.GetBytes(type));
        file.Write(data);
        file.Write(new byte[4]);
    }

    private static void BigEndian(byte[] into, int at, int value)
    {
        into[at] = (byte)(value >> 24);
        into[at + 1] = (byte)(value >> 16);
        into[at + 2] = (byte)(value >> 8);
        into[at + 3] = (byte)value;
    }
}
