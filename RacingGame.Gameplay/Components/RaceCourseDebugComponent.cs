using RacingGame.Gameplay.Race;
using Microsoft.Xna.Framework;
using Color = Microsoft.Xna.Framework.Color;
using XnaKeys = Microsoft.Xna.Framework.Input.Keys;

namespace RacingGame.Gameplay.Components;

/// <summary>
/// Debug lines from the start through the checkpoints and back. Hidden when a race world opens; F4 shows or hides them.
/// </summary>
public sealed class RaceCourseDebugComponent : EntityComponent
{
    private bool _isShown;

    public Color CourseColor { get; set; } = new(80, 190, 255);

    public override EntityComponent Clone()
    {
        return new RaceCourseDebugComponent
        {
            CourseColor = CourseColor,
        };
    }

    public override void Update(float elapsedTime)
    {
        if (Owner?.World?.Game == null)
        {
            return;
        }

        if (Owner.World.Game.InputComponent?.KeyboardManager.IsKeyJustPressed(XnaKeys.F4) == true)
        {
            _isShown = !_isShown;
        }

        if (!_isShown)
        {
            return;
        }

        List<Vector3> coursePoints = Owner.World.Entities
            .Where(static entity => entity.IsVisible
                && (entity.Name == RaceWorldNames.PlayerStartEntityName
                    || entity.Name.StartsWith(RaceWorldNames.CheckpointEntityNamePrefix, StringComparison.Ordinal)))
            .OrderBy(static entity => entity.Name, StringComparer.Ordinal)
            .Select(static entity => entity.RootComponent?.Position ?? Vector3.Zero)
            .ToList();

        if (coursePoints.Count < 2)
        {
            return;
        }

        for (int index = 0; index < coursePoints.Count - 1; index++)
        {
            Owner.World.Game.Line3dRendererComponent.AddLine(coursePoints[index], coursePoints[index + 1], CourseColor);
        }

        Owner.World.Game.Line3dRendererComponent.AddLine(coursePoints[^1], coursePoints[0], CourseColor);
    }
}