namespace RacingGame.Gameplay.Components;

/// <summary>
/// Advances a car by one frame, for the game and for the driving bench (<c>scripts/RgceDrivingBench</c>). The solvers never
/// step by more than 1/60 s: a longer frame is cut into equal steps, so that a car at full speed misses no bend and no rail.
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
