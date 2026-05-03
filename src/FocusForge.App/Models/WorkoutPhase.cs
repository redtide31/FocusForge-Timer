#nullable enable

namespace FocusForge.App.Models;

public enum WorkoutPhase
{
    Idle,
    Warmup,
    Work,
    Rest,
    SetRest,
    Cooldown,
    Complete,
    EccentricPhase,
    PauseBottom,
    ConcentricPhase,
    PauseTop
}
