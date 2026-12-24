using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using ExiledToolkit.Game;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using CozyCabin.Core;
using Numerics = System.Numerics;
using Object = UnityEngine.Object;

namespace CozyCabin.Adapters;

/// <summary>
/// Gives each piece its own model. Its furniture row names a prefab the game does not have; when the game asks for it, it
/// gets a copy of a stock prefab, so every part the game looks for is there: the collider, the bar over the piece, the
/// sounds, and the points where people stand, sit and lie. The stock meshes are swapped for the piece's, built from the
/// model file inside the DLL, on the stock material with our pictures. The model starts dark and still;
/// <see cref="PieceRigs"/> moves it. The stock dye palette gets our grey pictures and mask on the game's dye shader. If a
/// model cannot be built, the game gets the stock prefab, so the piece still works.
/// </summary>
internal static class PieceModel
{
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";
    internal const string ModelName = "ModPiece";
    private const string MaterialPrefix = ModelName + "_";

    /// <summary>How far the bar over the piece floats above it, in metres.</summary>
    private const float HeadBarAboveTop = 0.15f;

    /// <summary>Where people and pets go on a seat, in metres from the middle of the piece at floor height.</summary>
    private static readonly Dictionary<PieceKind, (string Point, UnityEngine.Vector3 At)[]> Points = new()
    {
        [PieceRows.RockingChair] = new[]
        {
            ("SitPoint", new UnityEngine.Vector3(0f, 0.47f, -0.39f)),
            ("PetPoint", new UnityEngine.Vector3(0f, 0.49f, -0.05f)),
            ("CenterPoint", new UnityEngine.Vector3(0f, 0.55f, 0f)),
        },
        [PieceRows.LogSofa] = new[]
        {
            // The left seat. The pillow is on the right one, and between them is a gap.
            ("SitPoint", new UnityEngine.Vector3(-0.4f, 0.44f, -0.47f)),
            ("Pos", new UnityEngine.Vector3(-0.4f, 0f, -0.65f)),
            ("SleepPoint", new UnityEngine.Vector3(0f, 0.7f, 0.05f)),
            ("PetPoint", new UnityEngine.Vector3(0.4f, 0.47f, -0.16f)),
            ("CenterPoint", new UnityEngine.Vector3(0f, 0.5f, 0f)),
        },
        [PieceRows.FurRug] = new[]
        {
            ("SleepPoint", new UnityEngine.Vector3(0f, 0.31f, 0f)),
            ("PetPoint", new UnityEngine.Vector3(0f, 0.05f, 0f)),
            ("CenterPoint", new UnityEngine.Vector3(0f, 0.2f, 0f)),
        },
        [PieceRows.WallHeater] = new[] { ("CenterPoint", new UnityEngine.Vector3(0f, 0f, 0f)) },
    };

    private static readonly Look[] Looks = PieceRows.All.Select(kind => new Look(kind)).ToArray();

    private static Action<string> _log = _ => { };
    private static GameObject? _holder;

    /// <param name="log">For the model's own lines; a hook that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "a piece may look like the stock furniture it is based on";

        _log = log;

        hooks.Patch(typeof(PieceModel), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveOurModel), consequence: ifMissed);
        hooks.Patch(typeof(PieceModel), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloadingOurModel), consequence: ifMissed);
    }

    /// <summary>The look whose prefab is at <paramref name="path"/>, or null.</summary>
    private static Look? LookAt(string? path)
    {
        for (var i = 0; i < Looks.Length; i++)
            if (Looks[i].Path == path) return Looks[i];

        return null;
    }

    private static bool GiveOurModel(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        try
        {
            __result = Template(look) ?? BattleResource.LoadPrefabWithFallback(look.StockPath);
        }
        catch (Exception ex)
        {
            if (!look.HasFailed) _log($"the {look.Name}'s model could not be built, so it looks like the stock furniture it is based on: {ex}");

            look.HasFailed = true;
            __result = BattleResource.LoadPrefabWithFallback(look.StockPath);
        }

        return false;
    }

    /// <summary>The game preloads every furniture prefab a level uses from its asset bundles, and ours are in none.</summary>
    private static bool SkipPreloadingOurModel(string __1) => LookAt(__1) == null;

    private static GameObject? Template(Look look)
    {
        if (look.Template != null && !look.Template.WasCollected) return look.Template;

        if (look.HasFailed) return null;

        var stock = BattleResource.LoadPrefabWithFallback(look.StockPath);

        if (stock == null)
        {
            _log($"the prefab {look.StockPath} is missing, so the {look.Name} has no model");
            look.HasFailed = true;

            return null;
        }

        look.Model ??= Glb.Read(Resource(look.Kind.ModelFile), PieceParts.Movers);

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("CozyCabin models");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        var copy = Object.Instantiate(stock, _holder.transform);

        copy.name = look.ResName;
        Build(copy, look, look.Model);
        look.Template = copy;

        return copy;
    }

    private static void Build(GameObject copy, Look look, Model model)
    {
        var root = copy.transform;
        var renderers = copy.GetComponentsInChildren<MeshRenderer>(true);
        var stockMaterial = renderers.Select(renderer => renderer.sharedMaterial).FirstOrDefault(material => material != null);
        var layer = renderers.Length > 0 ? renderers[0].gameObject.layer : copy.layer;

        _log($"building the {look.Name} on {look.StockPath}: {renderers.Length} mesh renderers, layer {layer}, shader {(stockMaterial == null ? "none" : stockMaterial.shader.name)}");

        if (stockMaterial == null) throw new InvalidOperationException("the stock prefab has no material to copy");

        // Only the stock meshes go; everything else on the prefab stays, so the game finds what it looks for.
        foreach (var renderer in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(renderer);

        foreach (var renderer in renderers) Object.DestroyImmediate(renderer);

        foreach (var filter in copy.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filter);

        var kind = look.Kind;
        var painted = PutPictures(new Material(stockMaterial), kind.Picture("D"), kind.Picture("M"), LoadPicture(kind.Picture("N"), linear: true, isSmall: false));

        painted.name = MaterialPrefix + kind.Part;

        if (kind.Glows) AddGlow(painted, kind);

        var ours = new GameObject(ModelName);
        var scale = root.lossyScale;

        ours.layer = layer;
        ours.transform.SetParent(root, false);
        ours.transform.localRotation = Quaternion.identity;
        ours.transform.localScale = new UnityEngine.Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        var made = new List<MeshRenderer>();
        var holders = Pivots(ours.transform, model, layer);

        foreach (var part in model.Parts)
            for (var i = 0; i < part.Meshes.Count; i++) made.Add(MakeMesh(holders[part.Name], $"{part.Name}_{i}", part.Meshes[i], painted, layer));

        // The model's middle is the middle of the piece's spot. Its feet go on the floor, and a wall piece hangs by its middle.
        var (min, max) = model.Bounds();

        ours.transform.localPosition = kind.IsOnWall ? UnityEngine.Vector3.zero : Divide(new UnityEngine.Vector3(0f, -min.Y, 0f), scale);

        var worldMin = ours.transform.TransformPoint(Unity(min));
        var worldMax = ours.transform.TransformPoint(Unity(max));

        foreach (var collider in copy.GetComponentsInChildren<BoxCollider>(true)) (collider.center, collider.size) = Fit(collider.transform, worldMin, worldMax);

        // People walk around a piece, but over a rug.
        foreach (var obstacle in copy.GetComponentsInChildren<NavMeshObstacle>(true))
        {
            (obstacle.center, obstacle.size) = Fit(obstacle.transform, worldMin, worldMax);

            if (kind == PieceRows.FurRug) obstacle.enabled = false;
        }

        if (root.Find("HeadBar") is { } bar && bar != null) bar.position = new UnityEngine.Vector3(bar.position.x, Math.Max(worldMin.y, worldMax.y) + HeadBarAboveTop, bar.position.z);

        PlacePoints(root, kind);

        if (kind.BurnsFuel) PieceEffects.PlaceFire(root, ours.transform, _log);
        else if (kind.Glows) PieceEffects.PlaceHeat(root, ours.transform, _log);

        var animator = copy.GetComponent<ModelAnimator>();

        if (animator != null)
        {
            var list = new Il2CppSystem.Collections.Generic.List<MeshRenderer>();

            foreach (var renderer in made) list.Add(renderer);

            animator.Renderers = list;
            animator.Skinneds = new Il2CppSystem.Collections.Generic.List<SkinnedMeshRenderer>();
        }
        else
        {
            _log($"the stock prefab has no model animator; the {look.Name} may not light up when picked");
        }

        if (kind.TakesDye) SetDyes(copy, kind, painted, made);

        _log($"{look.Name} model built: {model.TriangleCount} triangles, {made.Count} meshes");
    }

    private static void PlacePoints(Transform root, PieceKind kind)
    {
        if (!Points.TryGetValue(kind, out var points)) return;

        foreach (var (name, at) in points)
        {
            var point = root.Find(name);

            if (point == null) _log($"the stock prefab has no {name}, so people may not line up with the {kind.Name}");
            else point.localPosition = at;
        }
    }

    /// <summary>The middle and size of a box between two world corners, as <paramref name="at"/> measures them.</summary>
    private static (UnityEngine.Vector3 Center, UnityEngine.Vector3 Size) Fit(Transform at, UnityEngine.Vector3 worldMin, UnityEngine.Vector3 worldMax)
    {
        var min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = new UnityEngine.Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (var i = 0; i < 8; i++)
        {
            var corner = new UnityEngine.Vector3((i & 1) == 0 ? worldMin.x : worldMax.x, (i & 2) == 0 ? worldMin.y : worldMax.y, (i & 4) == 0 ? worldMin.z : worldMax.z);
            var point = at.InverseTransformPoint(corner);

            min = UnityEngine.Vector3.Min(min, point);
            max = UnityEngine.Vector3.Max(max, point);
        }

        return ((min + max) / 2f, max - min);
    }

    /// <summary>
    /// A holder for each part of the model that moves, at its own origin, hung on the part it belongs to.
    /// The body's meshes hang straight on the model.
    /// </summary>
    private static Dictionary<string, Transform> Pivots(Transform model, Model source, int layer)
    {
        var holders = new Dictionary<string, Transform> { [Glb.BodyName] = model };

        foreach (var part in source.Parts.Where(part => part.Name != Glb.BodyName))
        {
            var pivot = new GameObject(part.Name) { layer = layer };

            pivot.transform.SetParent(model, false);
            pivot.transform.localPosition = Unity(part.Pivot);
            holders[part.Name] = pivot.transform;
        }

        foreach (var part in source.Parts)
            if (part.Parent != null && holders.TryGetValue(part.Parent, out var parent)) holders[part.Name].SetParent(parent, true);

        return holders;
    }

    private static MeshRenderer MakeMesh(Transform parent, string name, ModelMesh source, Material material, int layer)
    {
        var piece = new GameObject(name) { layer = layer };

        piece.transform.SetParent(parent, false);

        piece.AddComponent<MeshFilter>().sharedMesh = NewMesh(name, source);

        var renderer = piece.AddComponent<MeshRenderer>();

        renderer.sharedMaterial = material;

        return renderer;
    }

    private static Mesh NewMesh(string name, ModelMesh source)
    {
        var mesh = new Mesh { name = name };

        if (source.Positions.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;

        mesh.vertices = source.Positions.Select(Unity).ToArray();
        mesh.normals = source.Normals.Select(Unity).ToArray();
        mesh.uv = source.Uvs.Select(uv => new UnityEngine.Vector2(uv.X, uv.Y)).ToArray();
        mesh.triangles = source.Triangles;
        mesh.RecalculateBounds();

        // The normal map needs these.
        mesh.RecalculateTangents();
        mesh.UploadMeshData(true);

        return mesh;
    }

    /// <summary>
    /// Fills the stock dye palette with the piece's own. The material gets one copy per dye on the game's dye shader
    /// (SL/LitDye, taken from the stock dyed materials), sharing one set of grey pictures and one mask, so the game
    /// colours the piece the way it colours its own furniture. The game swaps them in when the player dyes it. The
    /// colours come from the stock palette.
    /// </summary>
    private static void SetDyes(GameObject copy, PieceKind kind, Material painted, List<MeshRenderer> made)
    {
        var name = kind.Name;
        var palette = copy.GetComponent<FurnitureDyePalette>();
        var stock = palette?.Entries != null && palette.Entries.Length > 0 ? palette.Entries[0]?.Variants : null;
        var shader = stock != null && stock.Length > 0 ? stock[0]?.shader : null;

        if (palette == null || stock == null || shader == null)
        {
            _log($"the stock prefab has no dyed materials, so the {name} cannot be dyed");

            return;
        }

        var colours = new List<Color>();

        for (var i = 0; i < stock.Length; i++)
        {
            var stockDye = stock[i];

            if (stockDye == null || !stockDye.HasProperty("_DyeColor"))
            {
                _log($"the stock dye {i + 1} has no colour, so the {name} cannot be dyed");

                return;
            }

            colours.Add(stockDye.GetColor("_DyeColor"));
        }

        // Swapping the shader keeps every property both shaders share: our maps, colours and keywords.
        var grey = PutPictures(new Material(painted) { shader = shader }, kind.Picture("dyed_D"), kind.Picture("M"), painted.GetTexture("_BumpMap"));
        var variants = new Il2CppReferenceArray<Material>(colours.Count);

        grey.SetTexture("_DyeMask", LoadPicture(kind.Picture("dye_mask"), linear: true));

        for (var slot = 0; slot < colours.Count; slot++)
        {
            var variant = new Material(grey) { name = $"{painted.name}_Dye{slot + 1:00}" };

            variant.SetColor("_DyeColor", colours[slot]);
            variants[slot] = variant;
        }

        Object.DestroyImmediate(grey);

        palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(new[] { new FurnitureDyePalette.DyeEntry { BaseMaterial = painted, Variants = variants } });

        palette.Targets = new Il2CppReferenceArray<Renderer>(made.Count);

        for (var i = 0; i < made.Count; i++) palette.Targets[i] = made[i];

        _log($"{name} dyes: {colours.Count} colours on {shader.name}");
    }

    /// <summary>Puts our pictures on a copy of the stock piece's material, which keeps it lit like the game's furniture.</summary>
    private static Material PutPictures(Material material, string colours, string surface, Texture normals)
    {
        var colour = LoadPicture(colours, linear: false);

        // One picture holds metal in red, gloss in green and shading in blue, as the game's furniture has it.
        var metal = LoadPicture(surface, linear: true);

        foreach (var (map, picture) in new (string, Texture)[] { ("_BaseMap", colour), ("_MainTex", colour), ("_MetallicGlossMap", metal), ("_OcclusionMap", metal), ("_BumpMap", normals) })
            if (material.HasProperty(map)) SetPicture(material, map, picture);

        return material;
    }

    // The stock material may repeat or shift its pictures, and ours fit the model as they are.
    private static void SetPicture(Material material, string map, Texture picture)
    {
        material.SetTexture(map, picture);
        material.SetTextureScale(map, UnityEngine.Vector2.one);
        material.SetTextureOffset(map, UnityEngine.Vector2.zero);
    }

    /// <summary>
    /// A jpg from the DLL. A picture made in DXT1 stays packed on the graphics card at an eighth of the size; the normal
    /// map is left unpacked, because packing shows as steps in the shine.
    /// </summary>
    private static Texture2D LoadPicture(string file, bool linear, bool isSmall = true)
    {
        // LoadImage gives the texture the jpg's size.
        var texture = new Texture2D(4, 4, isSmall ? TextureFormat.DXT1 : TextureFormat.RGB24, true, linear)
        {
            name = MaterialPrefix + file,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,
        };

        if (!ImageConversion.LoadImage(texture, new Il2CppStructArray<byte>(Resource(file)), true)) throw new InvalidOperationException(file + " could not be read");

        return texture;
    }

    /// <summary>
    /// Gives the material a picture of what lights up, dark until <see cref="PieceRigs"/> sets a brightness on the placed
    /// piece. The game's dye shader has the same picture and colour, so a dyed piece glows too.
    /// </summary>
    private static void AddGlow(Material material, PieceKind kind)
    {
        SetPicture(material, "_EmissionMap", LoadPicture(kind.Picture("E"), linear: false));
        material.SetColor("_EmissionColor", Color.black);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

        // The game has no version of the shader with a glow alone, so the other maps are turned on with it.
        foreach (var keyword in new[] { "_EMISSION", "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) material.EnableKeyword(keyword);
    }

    private static UnityEngine.Vector3 Divide(UnityEngine.Vector3 v, UnityEngine.Vector3 by) => new(v.x / by.x, v.y / by.y, v.z / by.z);

    private static UnityEngine.Vector3 Unity(Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>One piece's model: where the game asks for it, the stock prefab it is built on, and the copy once built.</summary>
    private sealed class Look
    {
        public Look(PieceKind kind)
        {
            Kind = kind;
            Path = Folder + kind.ResName;
            StockPath = Folder + kind.StockPrefab;
        }

        public PieceKind Kind { get; }

        public string Name => Kind.Name;

        public string ResName => Kind.ResName;

        public string Path { get; }

        public string StockPath { get; }

        public GameObject? Template { get; set; }

        public Model? Model { get; set; }

        public bool HasFailed { get; set; }
    }

    internal static byte[] Resource(string name)
    {
        using var stream = typeof(PieceModel).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException("the mod's DLL is missing " + name);
        using var copy = new MemoryStream();

        stream.CopyTo(copy);

        return copy.ToArray();
    }
}
