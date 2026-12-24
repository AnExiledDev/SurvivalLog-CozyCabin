using System;

namespace CozyCabin.Core;

/// <summary>
/// How one piece moves or glows. The game says when the piece starts and stops, and <see cref="Step"/> moves it a little
/// closer to that each frame.
/// </summary>
public abstract class PieceMotion
{
    /// <summary>A change smaller than this can't be seen.</summary>
    protected const float Unseen = 0.004f;

    public bool IsOn { get; private set; }

    public void Set(bool isOn) => IsOn = isOn;

    /// <summary>Everything off at once, for a piece that leaves the world.</summary>
    public virtual void Reset() => IsOn = false;

    /// <summary>Moves the piece on. Returns false when nothing changed, so there is nothing to draw.</summary>
    public abstract bool Step(float seconds);

    /// <param name="time">Seconds to get about two thirds of the way there.</param>
    protected static float Ease(float from, float to, float time, float seconds) => from + (to - from) * (1f - MathF.Exp(-seconds / time));

    /// <summary>0 at <paramref name="low"/>, 1 at <paramref name="high"/>, with a soft start and end.</summary>
    protected static float Smooth(float low, float high, float value)
    {
        var share = Math.Clamp((value - low) / (high - low), 0f, 1f);

        return share * share * (3f - 2f * share);
    }

    /// <summary>A smooth random line from 0 to 1. Each seed gives another line.</summary>
    protected static float Noise(float at, float seed)
    {
        var whole = MathF.Floor(at);
        var from = Random(whole + seed * 57.3f);

        return from + (Random(whole + 1f + seed * 57.3f) - from) * Smooth(0f, 1f, at - whole);
    }

    private static float Random(float number)
    {
        var value = Math.Sin(number * 127.1) * 43758.5453;

        return (float)(value - Math.Floor(value));
    }
}

/// <summary>
/// The fireplace. The fire is full while there is fuel for <see cref="FullFireSeconds"/> of game time or more, and sinks
/// from there as the fuel runs out. When it goes out, the embers glow for about a minute.
/// </summary>
public sealed class FireMotion : PieceMotion
{
    /// <summary>Two hours of game time.</summary>
    public const float FullFireSeconds = 7200f;

    private const float LowestFlames = 0.42f;
    private const float LowestGlow = 0.62f;
    private const float EmberGlow = 0.6f;
    private const float EmberSeconds = 60f;

    // The light sways between these, like the light of the Heating Stove.
    private const float DimmestLight = 1.5f;
    private const float LightSway = 1.1f;

    private float _time;
    private float _fuel = 1f;
    private float _embers;
    private float _glow;
    private float _flames;
    private bool _wasDark = true;

    /// <summary>How high the fire burns, from 0 to 1.</summary>
    public float Flames => _flames < Unseen ? 0f : _flames;

    /// <summary>How big the flames are drawn, from 0 to 1. They shrink into the logs as the fire goes out.</summary>
    public float FlameSize => (0.35f + 0.65f * Flames) * Smooth(0.02f, 0.25f, Flames);

    /// <summary>How bright the embers and the lit bricks are.</summary>
    public float Glow => 1.5f * _glow * (Flames > 0.1f ? 0.8f + 0.2f * Flicker : 0.85f + 0.15f * Noise(_time * 0.9f, 9f));

    /// <summary>How bright the light on the room is.</summary>
    public float Light => (DimmestLight + LightSway * Flicker) * _glow * _glow * (0.25f + 0.75f * Flames);

    private float Flicker => Noise(_time * 8f, 3f);

    /// <param name="seconds">How long the fuel in the fireplace will last, in game time.</param>
    public void SetFuel(float seconds) => _fuel = Math.Clamp(seconds / FullFireSeconds, 0f, 1f);

    public override void Reset()
    {
        base.Reset();
        _flames = _glow = _embers = 0f;
        _wasDark = false;
    }

    public override bool Step(float seconds)
    {
        var isDark = !IsOn && _flames < Unseen && _glow < Unseen;

        // The first dark frame is drawn too, so the last of the glow goes.
        if (isDark && _wasDark) return false;

        _wasDark = isDark;
        _time += seconds;

        // A fire that was only just lit leaves no more embers than it had glow.
        _embers = IsOn ? Math.Min(_glow, EmberGlow) : Math.Max(0f, _embers - EmberGlow * seconds / EmberSeconds);
        _flames = Ease(_flames, IsOn ? LowestFlames + (1f - LowestFlames) * _fuel : 0f, 0.7f, seconds);
        _glow = isDark ? 0f : Ease(_glow, IsOn ? LowestGlow + (1f - LowestGlow) * _fuel : _embers, 0.9f, seconds);

        return true;
    }
}

/// <summary>The wall heater. Its tubes warm up and cool down, and nothing is drawn once they have.</summary>
public sealed class HeaterMotion : PieceMotion
{
    private const float WarmUpTime = 0.7f;

    private bool _isDrawn = true;

    /// <summary>How hot the tubes are, from 0 to 1.</summary>
    public float Heat { get; private set; }

    public float Glow => 1.9f * Heat;

    public float Light => 2.2f * Heat;

    public override void Reset()
    {
        base.Reset();
        Heat = 0f;
        _isDrawn = false;
    }

    public override bool Step(float seconds)
    {
        var target = IsOn ? 1f : 0f;

        if (Heat == target && _isDrawn) return false;

        var heat = Ease(Heat, target, WarmUpTime, seconds);

        Heat = Math.Abs(heat - target) < Unseen ? target : heat;
        _isDrawn = Heat == target;

        return true;
    }
}

/// <summary>The rocking chair. It rocks while someone sits in it, and swings out when they get up.</summary>
public sealed class RockMotion : PieceMotion
{
    /// <summary>How far it tips each way, in degrees.</summary>
    public const float MostTilt = 7f;

    /// <summary>One rock forward and back, in seconds.</summary>
    public const float RockSeconds = 2.6f;

    private const float SwayTime = 0.8f;

    /// <summary>The runners roll on the floor, so the chair moves this many metres for each radian it tips.</summary>
    private const float RollPerRadian = 1.15f;

    private float _phase;
    private float _sway;
    private bool _wasStill = true;

    /// <summary>How far the chair is tipped back, in degrees. Below 0 it tips forward.</summary>
    public float Tilt => MostTilt * _sway * MathF.Sin(_phase * 2f * MathF.PI);

    /// <summary>How far the chair has rolled back, in metres.</summary>
    public float Roll => RollPerRadian * Tilt * MathF.PI / 180f;

    public override void Reset()
    {
        base.Reset();
        _sway = _phase = 0f;
        _wasStill = false;
    }

    public override bool Step(float seconds)
    {
        var isStill = !IsOn && _sway < Unseen;

        // The first still frame is drawn too, so the chair stands level.
        if (isStill && _wasStill) return false;

        // Each sitting starts from level, with no jump.
        if (_wasStill) _phase = 0f;

        _wasStill = isStill;
        _phase = (_phase + seconds / RockSeconds) % 1f;
        _sway = isStill ? 0f : Ease(_sway, IsOn ? 1f : 0f, SwayTime, seconds);

        return true;
    }
}
