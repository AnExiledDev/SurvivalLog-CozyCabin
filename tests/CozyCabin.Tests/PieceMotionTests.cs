using CozyCabin.Core;
using Xunit;

namespace CozyCabin.Tests;

/// <summary>How the fire burns, the heater glows and the chair rocks over time, frame by frame.</summary>
public class PieceMotionTests
{
    private const float Frame = 1f / 60f;

    /// <summary>Runs the motion for this long and says how many frames had something to draw.</summary>
    private static int Run(PieceMotion motion, float seconds)
    {
        var drawn = 0;

        for (var i = 0; i < seconds / Frame; i++)
            if (motion.Step(Frame)) drawn++;

        return drawn;
    }

    private static FireMotion Burning(float fuelSeconds)
    {
        var fire = new FireMotion();

        fire.SetFuel(fuelSeconds);
        fire.Set(true);
        Run(fire, 10f);

        return fire;
    }

    // A piece nobody uses must cost nothing, whatever kind it is.
    [Fact]
    public void APieceThatWasNeverTurnedOnDrawsNothing()
    {
        Assert.All(new PieceMotion[] { new FireMotion(), new HeaterMotion(), new RockMotion() }, motion => Assert.Equal(0, Run(motion, 2f)));
    }

    [Fact]
    public void ALitFireBurnsAndKeepsMoving()
    {
        var fire = Burning(FireMotion.FullFireSeconds);

        Assert.InRange(fire.Flames, 0.95f, 1f);
        Assert.InRange(fire.FlameSize, 0.95f, 1f);

        var lights = new List<float>();

        for (var i = 0; i < 120; i++)
        {
            Assert.True(fire.Step(Frame));
            lights.Add(fire.Light);
        }

        Assert.True(lights.Max() - lights.Min() > 0.3f, "the light does not flicker");
    }

    [Fact]
    public void TheFireSinksAsTheFuelRunsLowButStaysAFire()
    {
        var full = Burning(FireMotion.FullFireSeconds);
        var half = Burning(FireMotion.FullFireSeconds / 2f);
        var nearlyOut = Burning(60f);

        Assert.True(full.Flames > half.Flames && half.Flames > nearlyOut.Flames);
        Assert.InRange(nearlyOut.Flames, 0.3f, 0.5f);
        Assert.True(nearlyOut.FlameSize > 0.3f);
    }

    [Fact]
    public void FuelForLongerThanAFullFireNeedsMakesItNoBigger()
    {
        Assert.Equal(Burning(FireMotion.FullFireSeconds).Flames, Burning(FireMotion.FullFireSeconds * 20f).Flames, 3);
    }

    [Fact]
    public void WhenTheFireGoesOutTheFlamesGoFirstAndTheEmbersFadeToDark()
    {
        var fire = Burning(FireMotion.FullFireSeconds);

        fire.Set(false);
        Run(fire, 8f);

        Assert.Equal(0f, fire.FlameSize);
        Assert.True(fire.Glow > 0.3f, "the embers went out with the flames");

        Run(fire, 90f);

        Assert.Equal(0f, fire.Glow);
        Assert.Equal(0f, fire.Light);
        Assert.Equal(0, Run(fire, 2f));
    }

    [Fact]
    public void TheHeaterWarmsUpThenStopsDrawing()
    {
        var heater = new HeaterMotion();

        heater.Set(true);
        Run(heater, 0.3f);

        Assert.InRange(heater.Heat, 0.1f, 0.9f);

        Run(heater, 10f);

        Assert.Equal(1f, heater.Heat);
        Assert.Equal(0, Run(heater, 2f));
    }

    [Fact]
    public void TheHeaterGoesDarkWhenItsPowerIsCut()
    {
        var heater = new HeaterMotion();

        heater.Set(true);
        Run(heater, 10f);
        heater.Set(false);

        Assert.True(Run(heater, 10f) > 0);
        Assert.Equal((0f, 0f), (heater.Glow, heater.Light));
    }

    [Fact]
    public void TheChairRocksBothWaysAsFarAsItShould()
    {
        var chair = new RockMotion();
        var tilts = new List<float>();

        chair.Set(true);
        Run(chair, 6f);

        for (var i = 0; i < RockMotion.RockSeconds / Frame; i++)
        {
            chair.Step(Frame);
            tilts.Add(chair.Tilt);
        }

        Assert.InRange(tilts.Max(), RockMotion.MostTilt * 0.95f, RockMotion.MostTilt);
        Assert.InRange(tilts.Min(), -RockMotion.MostTilt, -RockMotion.MostTilt * 0.95f);
    }

    // A jump would show, and would throw the person sitting in it.
    [Fact]
    public void TheChairNeverJumps()
    {
        var chair = new RockMotion();
        var last = 0f;

        chair.Set(true);

        for (var i = 0; i < 1200; i++)
        {
            if (i == 700) chair.Set(false);

            chair.Step(Frame);
            Assert.InRange(Math.Abs(chair.Tilt - last), 0f, 0.4f);
            last = chair.Tilt;
        }
    }

    [Fact]
    public void TheChairSettlesLevelWhenTheyGetUp()
    {
        var chair = new RockMotion();

        chair.Set(true);
        Run(chair, 5.3f);
        chair.Set(false);
        Run(chair, 15f);

        Assert.Equal((0f, 0f), (chair.Tilt, chair.Roll));
        Assert.Equal(0, Run(chair, 2f));
    }

    // The game can use the same model again for another piece, which must not start out lit or tipped.
    [Fact]
    public void AResetPieceIsDrawnOnceAsOffAndStaysOff()
    {
        var chair = new RockMotion();
        var fire = Burning(FireMotion.FullFireSeconds);
        var heater = new HeaterMotion();

        chair.Set(true);
        heater.Set(true);
        Run(chair, 3.1f);
        Run(heater, 5f);

        Assert.All(new PieceMotion[] { chair, fire, heater }, motion =>
        {
            motion.Reset();
            Assert.Equal(1, Run(motion, 2f));
        });
        Assert.Equal((0f, 0f, 0f, 0f), (chair.Tilt, fire.Glow, fire.FlameSize, heater.Glow));
    }
}
