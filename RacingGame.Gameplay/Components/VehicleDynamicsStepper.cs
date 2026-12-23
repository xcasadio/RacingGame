namespace RacingGame.Gameplay.Components;

/// <summary>
/// Advances a car by one frame, for the game and for the driving bench (<c>scripts/RgceDrivingBench</c>). The solvers never
/// step by more than 1/60 s: a longer frame is cut into equal steps, so that a car at full speed misses no bend and no rail.
/// <para/>
/// The game runs with a fixed step of 1/60 s (<c>IsFixedTimeStep</c>), whatever the rate of the display: its cars only ever see
/// that step, or several of them after a slow frame. Shorter steps exist in the bench only, where a turn in simulation mode at 144
/// steps per second differs by about 3% from the same turn at 60; that would matter only if the game left its fixed step.
/// </summary>
internal static class VehicleDynamicsStepper
{
    private const float StepsPerSecond = 60f;
    private const int MaximumSteps = 30;

    // A frame of 1/60 s, rounded up or down by its clock, stays one step.
    private const float StepRounding = 0.01f;

    public static void Advance(IVehicleDynamicsSolver solver, VehicleDynamicsExecutionContext context)
    {
        int steps = Math.Clamp((int)MathF.Ceiling((context.ElapsedTime * StepsPerSecond) - StepRounding), 1, MaximumSteps);
        VehicleDynamicsExecutionContext stepContext = steps == 1 ? context : context.WithElapsedTime(context.ElapsedTime / steps);
        for (int step = 0; step < steps; step++)
        {
            solver.Update(stepContext);
        }
    }
}
