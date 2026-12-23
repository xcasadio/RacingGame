namespace RacingGame.Gameplay.Components;

/// <summary>Advances a car by one frame, for the game and for the driving bench (<c>scripts/RgceDrivingBench</c>).</summary>
internal static class VehicleDynamicsStepper
{
    public static void Advance(IVehicleDynamicsSolver solver, VehicleDynamicsExecutionContext context)
    {
        solver.Update(context);
    }
}
