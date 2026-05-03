#nullable enable

using FocusForge.App.Models;
using FocusForge.App.Services;

namespace FocusForge.Tests;

public class StudySessionEngineTests
{
    [Fact]
    public void Skip_AdvancesThroughFocusBreakAndCompletion()
    {
        var preset = new StudyPreset
        {
            FocusMinutes = 1,
            ShortBreakMinutes = 1,
            LongBreakMinutes = 1,
            RoundsBeforeLongBreak = 1,
            AutoStartFocus = false,
            AutoStartBreaks = true,
        };
        using var engine = new StudySessionEngine(preset);
        var completed = false;
        engine.SessionCompleted += () => completed = true;

        engine.Start();
        Assert.Equal(StudySessionState.Focus, engine.CurrentState);

        engine.Skip();
        Assert.Equal(StudySessionState.LongBreak, engine.CurrentState);
        Assert.Equal(1, engine.CompletedBlocksToday);

        engine.Skip();
        Assert.Equal(StudySessionState.Completed, engine.CurrentState);
        Assert.True(completed);
    }

    [Fact]
    public void Start_DoesNotResetDailyTotalsForSameDay()
    {
        var preset = new StudyPreset
        {
            FocusMinutes = 1,
            ShortBreakMinutes = 1,
            LongBreakMinutes = 1,
            RoundsBeforeLongBreak = 1,
            AutoStartFocus = false,
            AutoStartBreaks = false,
        };
        using var engine = new StudySessionEngine(preset);

        engine.Start();
        engine.Skip();
        Assert.Equal(1, engine.CompletedBlocksToday);
        Assert.Equal(1, engine.FocusMinutesToday);

        engine.Start();
        Assert.Equal(1, engine.CompletedBlocksToday);
        Assert.Equal(1, engine.FocusMinutesToday);
    }
}
