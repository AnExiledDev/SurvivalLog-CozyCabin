using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using CozyCabin.Core;
using UnityEngine;

namespace CozyCabin.Adapters;

/// <summary>
/// Moves and lights the pieces in the world. The game tells a piece's model when it starts and stops, when its power
/// changes and when its fuel changes; these hooks listen to that. Between those, only a piece that is changing is drawn.
/// </summary>
internal static class PieceRigs
{
    private static readonly Dictionary<IntPtr, Rig> Rigs = new();
    private static Action<string> _log = _ => { };
    private static bool _hasFailed;

    /// <param name="log">For a hook that fails while the game runs; one that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "a piece's fire, glow or rocking may not match what it is doing";

        _log = log;

        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "ApplyModelState", postfix: nameof(AfterState), consequence: ifMissed);
        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "OnFurnitureIsPoweredChanged", postfix: nameof(AfterPower), consequence: ifMissed);
        hooks.Patch(typeof(PieceRigs), typeof(Furniture), "NotifyHeaterFuelUpdated", postfix: nameof(AfterFuel), consequence: ifMissed);
        hooks.Patch(typeof(PieceRigs), typeof(AgentModel), "OnDestroy", prefix: nameof(BeforeDestroy), consequence: ifMissed);
    }

    private static void AfterState(AgentModel __instance, string __0)
    {
        // The wall heater follows its power. The states are not sent for it.
        if (__0 is not (PieceRows.RunState or PieceRows.StopState) || RigOf(__instance) is not { } rig || rig.Motion is HeaterMotion) return;

        rig.Motion.Set(__0 == PieceRows.RunState);

        if (rig.Motion is FireMotion fire) ReadFuel(fire, __instance.logicInstanceId);
    }

    /// <summary>The game sends this to every model, so ours are picked out by the id.</summary>
    private static void AfterPower(AgentModel __instance, long __0, bool __1)
    {
        if (__instance.logicInstanceId != __0) return;

        if (RigOf(__instance)?.Motion is HeaterMotion heater) heater.Set(__1);
    }

    /// <summary>Runs when fuel is added or taken out, and on each step of the game's clock that burns some.</summary>
    private static void AfterFuel(Furniture __instance)
    {
        try
        {
            if (Rigs.Count == 0 || __instance.AgentConfigId != PieceRows.Fireplace.Ids.Furniture) return;

            var id = __instance.InstanceId;

            foreach (var rig in Rigs.Values)
                if (rig.InstanceId == id && !rig.IsGone && rig.Motion is FireMotion fire) ReadFuel(fire, id);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    // The game may use the model again for another piece, so it goes back to dark.
    private static void BeforeDestroy(AgentModel __instance) => RigOf(__instance, makes: false)?.Motion.Reset();

    private static void ReadFuel(FireMotion fire, long instanceId)
    {
        try
        {
            var agent = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(instanceId);

            if (agent != null && AgentTools.GetAgentComponent<GeneratorFuelComponent>(agent) is { } fuel) fire.SetFuel(fuel.GetRemainingGameSeconds());
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static void Fail(Exception ex)
    {
        if (!_hasFailed) _log("a piece's fire, glow or rocking could not follow the game: " + ex);

        _hasFailed = true;
    }

    /// <summary>The moving parts of the piece this model shows, or null for any other furniture, person or pet.</summary>
    private static Rig? RigOf(AgentModel? model, bool makes = true)
    {
        try
        {
            if (model == null || PieceRows.OfFurniture(model.configId) is not { } kind || MotionFor(kind) is not { } motion) return null;

            var body = model.Obj;

            if (body == null) return null;

            if (!Rigs.TryGetValue(body.Pointer, out var rig) || rig.IsGone)
            {
                // The piece looks like the stock one when its own model could not be built, and nothing moves then.
                var ours = makes ? body.transform.Find(PieceModel.ModelName) : null;

                if (ours == null) return null;

                Rigs[body.Pointer] = rig = Rig.Of(body.transform, ours, motion);
            }

            rig.InstanceId = model.logicInstanceId;

            return rig;
        }
        catch (Exception ex)
        {
            Fail(ex);

            return null;
        }
    }

    private static Func<PieceMotion>? MotionFor(PieceKind kind) =>
        kind.BurnsFuel ? NewFire : kind.Rocks ? NewRock : kind.Glows ? NewHeater : null;

    // Kept, so asking about a piece makes nothing.
    private static readonly Func<PieceMotion> NewFire = () => new FireMotion();
    private static readonly Func<PieceMotion> NewRock = () => new RockMotion();
    private static readonly Func<PieceMotion> NewHeater = () => new HeaterMotion();

    /// <summary>
    /// Called every frame on the main thread. Returns at once when there is no piece, and passes over one that is still.
    /// A fire flickers and a chair rocks between the game's events, so this has to run each frame while one does.
    /// </summary>
    public static void Animate()
    {
        if (Rigs.Count == 0) return;

        var seconds = Time.deltaTime;
        List<IntPtr>? gone = null;

        foreach (var pair in Rigs)
        {
            if (pair.Value.IsGone) (gone ??= new List<IntPtr>()).Add(pair.Key);
            else if (pair.Value.Motion.Step(seconds)) pair.Value.Draw();
        }

        if (gone == null) return;

        foreach (var key in gone) Rigs.Remove(key);
    }

    /// <summary>One piece in the world.</summary>
    private abstract class Rig
    {
        private readonly Transform _body;

        protected Rig(Transform body, PieceMotion motion)
        {
            _body = body;
            Motion = motion;
        }

        public PieceMotion Motion { get; }

        public long InstanceId { get; set; }

        // Unity's == null asks the game every frame; a zero cached pointer gives the same answer without the call.
        public bool IsGone => _body is null || _body.WasCollected || _body.m_CachedPtr == IntPtr.Zero;

        public abstract void Draw();

        public static Rig Of(Transform root, Transform body, Func<PieceMotion> motion) => motion() switch
        {
            FireMotion fire => new FireRig(body, fire),
            HeaterMotion heater => new HeaterRig(body, heater),
            RockMotion rock => new RockRig(root, body, rock),
            var other => throw new InvalidOperationException("no rig for " + other.GetType().Name),
        };
    }

    /// <summary>What a glowing piece lights up: its own surface and the room around it.</summary>
    private sealed class Glow
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private readonly MeshRenderer[] _renderers;
        private readonly MaterialPropertyBlock _block = new();
        private readonly Light? _light;

        public Glow(Transform body)
        {
            // A Christmas look's lights shine on their own. Exiled's Toolkit names the meshes it adds this way.
            _renderers = body.GetComponentsInChildren<MeshRenderer>(true).Where(renderer => !renderer.name.Contains("_xmas", StringComparison.Ordinal)).ToArray();
            _light = body.Find(PieceEffects.PieceLight) is { } light && light != null ? light.GetComponent<Light>() : null;
        }

        /// <summary>The brightness is set on the placed piece and not its material, so two pieces can differ and a new dye keeps the glow.</summary>
        public void Set(float surface, float light)
        {
            foreach (var renderer in _renderers)
            {
                renderer.GetPropertyBlock(_block);
                _block.SetColor(EmissionColor, new Color(surface, surface, surface));
                renderer.SetPropertyBlock(_block);
            }

            if (_light == null) return;

            // A light that is off does not count towards how many the game can show.
            _light.enabled = light > 0.01f;
            _light.intensity = light;
        }
    }

    private sealed class FireRig : Rig
    {
        private readonly FireMotion _motion;
        private readonly Glow _glow;
        private readonly Flames _tall;
        private readonly Flames _low;
        private readonly Flames _sparks;

        public FireRig(Transform body, FireMotion motion) : base(body, motion)
        {
            _motion = motion;
            _glow = new Glow(body);
            _tall = new Flames(body, PieceEffects.TallFlames);
            _low = new Flames(body, PieceEffects.LowFlames);
            _sparks = new Flames(body, PieceEffects.Sparks);
        }

        public override void Draw()
        {
            var size = _motion.FlameSize;

            _glow.Set(_motion.Glow, _motion.Light);
            _tall.Set(size, PieceEffects.TallFlamesAt(size));
            _low.Set(size, PieceEffects.LowFlamesAt(size));
            _sparks.Set(size);
        }
    }

    private sealed class Flames
    {
        private readonly Transform? _place;
        private readonly ParticleSystem? _particles;
        private bool _isBurning;

        public Flames(Transform body, string name)
        {
            _place = body.Find(name);
            _particles = _place == null ? null : _place.GetComponent<ParticleSystem>();
        }

        public void Set(float size, Vector3 at)
        {
            Set(size);

            if (_place != null) _place.localPosition = at;
        }

        public void Set(float size)
        {
            if (_place == null || _particles == null) return;

            var isBurning = size > 0f;

            if (isBurning) _place.localScale = new Vector3(size, size, size);

            if (isBurning == _isBurning) return;

            _isBurning = isBurning;

            if (isBurning) _particles.Play(true);
            else _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private sealed class HeaterRig : Rig
    {
        private readonly HeaterMotion _motion;
        private readonly Glow _glow;

        public HeaterRig(Transform body, HeaterMotion motion) : base(body, motion)
        {
            _motion = motion;
            _glow = new Glow(body);
        }

        public override void Draw() => _glow.Set(_motion.Glow, _motion.Light);
    }

    /// <summary>The chair and the point the game sits people at, which it follows all the time they sit.</summary>
    private sealed class RockRig : Rig
    {
        private readonly RockMotion _motion;
        private readonly Transform _chair;
        private readonly Transform? _seat;
        private readonly Vector3 _chairRest;
        private readonly Vector3 _pivotToSeat;
        private readonly Vector3 _pivot;
        private readonly Quaternion _seatTurn;

        public RockRig(Transform root, Transform body, RockMotion motion) : base(body, motion)
        {
            _motion = motion;
            _chair = body.Find(PieceParts.Rock);
            _chairRest = _chair.localPosition;
            _seat = root.Find("SitPoint");

            if (_seat == null) return;

            // The seat hangs on the furniture and the chair on our model, which can stand a little off its middle.
            _pivot = root.InverseTransformPoint(_chair.position);
            _pivotToSeat = _seat.localPosition - _pivot;
            _seatTurn = _seat.localRotation;
        }

        public override void Draw()
        {
            var tilt = Quaternion.AngleAxis(_motion.Tilt, Vector3.right);
            var roll = new Vector3(0f, 0f, _motion.Roll);

            _chair.localPosition = _chairRest + roll;
            _chair.localRotation = tilt;

            if (_seat == null) return;

            _seat.localPosition = _pivot + roll + tilt * _pivotToSeat;
            _seat.localRotation = tilt * _seatTurn;
        }
    }
}
