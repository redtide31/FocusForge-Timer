#nullable enable

using FocusForge.App.Models;
using FocusForge.App.Services;

namespace FocusForge.Tests;

public class WorkoutEngineTests
{
    [Fact]
    public void Tabata_Skip_WalksExpectedPhases()
    {
        var preset = new WorkoutPreset
        {
            WorkoutType = WorkoutType.Tabata,
            WorkSeconds = 1,
            RestSeconds = 1,
            Rounds = 1,
            Sets = 1,
        };
        using var engine = new WorkoutEngine(preset);

        engine.Start();
        Assert.Equal(WorkoutPhase.Work, engine.CurrentPhase);
        Assert.Equal(1, engine.CurrentRound);
        Assert.Equal(TimeSpan.FromSeconds(1), engine.CurrentStepDuration);

        engine.Skip();
        Assert.Equal(WorkoutPhase.Rest, engine.CurrentPhase);
        Assert.Equal(TimeSpan.FromSeconds(1), engine.CurrentStepDuration);

        engine.Skip();
        Assert.Equal(WorkoutPhase.Complete, engine.CurrentPhase);
    }

    [Fact]
    public void Tempo_Skip_WalksExpectedPhases()
    {
        var preset = new WorkoutPreset
        {
            WorkoutType = WorkoutType.Tempo,
            EccentricSeconds = 1,
            PauseBottomSeconds = 1,
            ConcentricSeconds = 1,
            PauseTopSeconds = 0,
            Reps = 1,
            TempoSets = 1,
        };
        using var engine = new WorkoutEngine(preset);

        engine.Start();
        Assert.Equal(WorkoutPhase.EccentricPhase, engine.CurrentPhase);
        Assert.Equal(1, engine.CurrentRep);

        engine.Skip();
        Assert.Equal(WorkoutPhase.PauseBottom, engine.CurrentPhase);

        engine.Skip();
        Assert.Equal(WorkoutPhase.ConcentricPhase, engine.CurrentPhase);
    }
}
