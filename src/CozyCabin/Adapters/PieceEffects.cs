using System;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyCabin.Adapters;

/// <summary>
/// Moves the fire and the lights of the stock heaters onto our models. The sounds stay where the game turns them on and off.
/// Everything placed here starts dark, and <see cref="PieceRigs"/> lights it.
/// </summary>
internal static class PieceEffects
{
    // Our names for them, on our model.
    internal const string TallFlames = "TallFlames", LowFlames = "LowFlames", Sparks = "Sparks", PieceLight = "PieceLight";

    // Where they go, in metres from the model's origin. The room is on the -Z side.
    private static readonly Vector3 FireLightAt = new(0f, 0.66f, -0.6f);
    private static readonly Vector3 SparksAt = new(0f, 0.3f, 0.12f);
    private static readonly Vector3 HeaterLightAt = new(-0.05f, 0f, -0.32f);

    /// <summary>The low flames sit between the logs and the tall ones rise over them. Both sink into the logs as they shrink.</summary>
    internal static Vector3 TallFlamesAt(float size) => new(0f, 0.26f + 0.235f * size, 0.12f);

    internal static Vector3 LowFlamesAt(float size) => new(0f, 0.2f + 0.085f * size, 0.09f);

    /// <summary>The Heating Stove's fire, spread out to fit our hearth.</summary>
    public static void PlaceFire(Transform root, Transform ours, Action<string> log)
    {
        var run = root.Find("FX_Run");

        if (run == null)
        {
            log("the Heating Stove has no FX_Run, so the Fireplace shows no flames and lights nothing around it");

            return;
        }

        Move(run, "FireLight", ours, PieceLight, FireLightAt, log, light => SetLight(light, new Color(1f, 0.65f, 0.28f), 5f));

        // The low flames are a second copy of the tall ones, so they are copied before the tall ones move.
        if (Child(run, "LargeFlames") is { } tall) Object.Instantiate(tall.gameObject, run).name = LowFlames;

        Move(run, "LargeFlames", ours, TallFlames, TallFlamesAt(1f), log, SetTallFlames);
        Move(run, LowFlames, ours, LowFlames, LowFlamesAt(1f), log, part => SetLowFlames(part, Child(run, "Flame_Big")));
        Move(run, "Sparks", ours, Sparks, SparksAt, log, SetSparks);
    }

    /// <summary>The Electric Heater's lights shine around its legs, so one of them moves to our tubes and the rest go.</summary>
    public static void PlaceHeat(Transform root, Transform ours, Action<string> log)
    {
        var lit = root.Find("Plant_Light");

        if (lit == null)
        {
            log("the Electric Heater has no Plant_Light, so the Wall Heater lights nothing around it");

            return;
        }

        Move(lit, "Point Light", ours, PieceLight, HeaterLightAt, log, light => SetLight(light, new Color(1f, 0.5f, 0.18f), 2.5f));

        foreach (var name in new[] { "InnerGlow", "CoilQuad", "FrontGlow", "HeatHaze" })
            if (lit.Find(name) is { } part && part != null) Object.DestroyImmediate(part.gameObject);
    }

    private static Transform? Child(Transform from, string name) =>
        from.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

    /// <summary>One missing or changed part leaves the others working.</summary>
    private static void Move(Transform from, string stockName, Transform ours, string name, Vector3 at, Action<string> log, Action<GameObject> set)
    {
        var part = Child(from, stockName);

        if (part == null)
        {
            log($"the stock prefab has no {stockName}, so the piece goes without it");

            return;
        }

        part.SetParent(ours, false);
        part.localPosition = at;
        part.localScale = Vector3.one;
        part.name = name;
        part.gameObject.SetActive(true);

        try
        {
            set(part.gameObject);
        }
        catch (Exception ex)
        {
            log($"{stockName} could not be set up for our model, so it is left out: {ex}");
            Object.DestroyImmediate(part.gameObject);
        }
    }

    private static void SetLight(GameObject part, Color colour, float range)
    {
        // The stock flicker would fight ours over the brightness.
        foreach (var script in part.GetComponents<MonoBehaviour>())
            if (script.GetIl2CppType().Name.Contains("Flicker")) Object.DestroyImmediate(script);

        var light = part.GetComponent<Light>();

        light.type = LightType.Point;
        light.color = colour;
        light.range = range;
        light.intensity = 0f;
        light.enabled = false;
    }

    private static void SetTallFlames(GameObject part)
    {
        var flames = Prepare(part);
        var main = flames.main;
        var shape = flames.shape;

        main.maxParticles = 20;
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.62f);
        SetRate(flames, 3f);

        // The circle lies flat, so its Y is the hearth's depth.
        shape.radius = 0.23f;
        shape.scale = new Vector3(1f, 0.35f, 1f);
        SetColour(flames, new Color(0.357f, 0.652f, 0.116f), 0.12f, 0.78f);
    }

    /// <param name="stove">
    /// The stove's own low flames, or null. They lie on a mesh made for its narrow door, and the game is built without
    /// the calls that would stand them up, so only their picture is used here.
    /// </param>
    private static void SetLowFlames(GameObject part, Transform? stove)
    {
        var flames = Prepare(part);
        var main = flames.main;
        var shape = flames.shape;
        var picture = stove == null ? null : stove.GetComponent<ParticleSystemRenderer>()?.sharedMaterial;

        if (picture != null) part.GetComponent<ParticleSystemRenderer>().sharedMaterial = picture;

        main.maxParticles = 50;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        SetRate(flames, 10f);

        // A flat circle, stretched along the logs.
        shape.radius = 0.25f;
        shape.scale = new Vector3(1f, 0.5f, 1f);
        SetColour(flames, new Color(0.217f, 0.4f, 0.069f), 0.05f, 0.95f);
    }

    private static void SetSparks(GameObject part) => Prepare(part);

    /// <summary>What all three need: no fire until it is lit, and flames that move and shrink with our model.</summary>
    private static ParticleSystem Prepare(GameObject part)
    {
        var particles = part.GetComponent<ParticleSystem>();
        var main = particles.main;

        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;

        return particles;
    }

    private static void SetRate(ParticleSystem particles, float perSecond)
    {
        var emission = particles.emission;

        emission.rateOverTime = new ParticleSystem.MinMaxCurve(perSecond);
    }

    /// <param name="colour">Linear. The material's glow is added on top.</param>
    /// <param name="shownBy">The share of a flame's life by which it has faded in.</param>
    /// <param name="fadesFrom">The share of its life from which it fades out.</param>
    private static void SetColour(ParticleSystem particles, Color colour, float shownBy, float fadesFrom)
    {
        var main = particles.main;
        var overLife = particles.colorOverLifetime;
        var gradient = new Gradient();
        var shown = colour.gamma;

        gradient.SetKeys(
            new Il2CppStructArray<GradientColorKey>(new[] { new GradientColorKey(shown, 0f), new GradientColorKey(shown, 1f) }),
            new Il2CppStructArray<GradientAlphaKey>(new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, shownBy), new GradientAlphaKey(1f, fadesFrom), new GradientAlphaKey(0f, 1f) }));

        main.startColor = new ParticleSystem.MinMaxGradient(Color.white);
        overLife.enabled = true;
        overLife.color = new ParticleSystem.MinMaxGradient(gradient);
    }
}
