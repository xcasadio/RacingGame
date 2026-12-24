using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Components;
using RacingGame.Gameplay.GameFramework;
using RacingGame.Gameplay.Race;
using RacingGame.Gameplay.Track;

namespace RgceDrivingBench;

/// <summary>The trials of the bench: each one drives a new car and writes what its position did.</summary>
internal sealed class DrivingTrials
{
    private const float Frame = 1f / 60f;
    private const float GuardRailInset = 0.25f;

    private readonly BenchReport _report;
    // Wide enough for every circle and every run up to a guard rail; long enough for a minute at top speed.
    private readonly BenchTrack _plain = BenchTrack.CreateStraight(6000f, 2000f);

    public DrivingTrials(BenchReport report)
    {
        _report = report;
    }

    public void RunStraightLine(int carIndex, VehicleDrivingMode mode)
    {
        CarTargets targets = BenchTargets.Cars[carIndex];
        string name = Name(carIndex, mode);

        BenchCar car = CreateOnPlain(carIndex, mode);
        car.Step(0f, 0f);
        _report.AtMost(name + " rest", "tachometer", car.Tachometer, 0.001f);
        _report.AtMost(name + " rest", "wheel radians", MathF.Abs(car.Wheels[0].RotationAngleRadians), 0.0001f);
        car = CreateOnPlain(carIndex, mode);
        WriteLaunch(name + " forward", car, 1f, targets.Forward, BenchTargets.ForwardJudgedFrom(mode), BenchTargets.SpeedTolerance(mode), BenchTargets.DistanceTolerance(mode));
        while (car.Time < 60f)
        {
            car.Step(1f, 0f);
        }

        _report.Near(name + " top speed", "world mph", car.WorldMph, targets.TopSpeedMph, BenchTargets.TopSpeedTolerance(mode));
        _report.Note(name + " top speed", "world units/s", car.WorldSpeed);
        WriteMeterGap(name + " top speed", car);
        float wheelAngle = VehicleWheelVisualComponent.ComputeVisibleSpinAngle(car.Profile.WheelDefinitions[0], car.Wheels[0]);
        float wheelDistance = car.Distance;
        for (int frame = 0; frame < 60; frame++)
        {
            car.Step(1f, 0f);
        }

        wheelAngle = VehicleWheelVisualComponent.ComputeVisibleSpinAngle(car.Profile.WheelDefinitions[0], car.Wheels[0]) - wheelAngle;
        _report.Near(name + " top speed", "wheel radians in 1 s", wheelAngle, (car.Distance - wheelDistance) / 1.75f, 0.01f);
        _report.Note(name + " top speed", "engine rpm", car.EngineRpm);

        WriteSlowdown(name + " brake", car, -1f, targets.Brake, BenchTargets.DistanceTolerance(mode), judged: true);

        car = CreateOnPlain(carIndex, mode, start: 2900f);
        Accelerate(car, 40f);
        WriteSlowdown(name + " coast", car, 0f, targets.Coast, BenchTargets.DistanceTolerance(mode), judged: mode == VehicleDrivingMode.Arcade);

        car = CreateOnPlain(carIndex, mode, start: 0f);
        WriteLaunch(name + " reverse", car, -1f, targets.Reverse, 2f, BenchTargets.ReverseSpeedTolerance(mode), BenchTargets.ReverseDistanceTolerance(mode));
        while (car.Time < 40f)
        {
            car.Step(-1f, 0f);
        }

        _report.Near(name + " reverse top speed", "world mph", car.WorldMph, targets.ReverseTopSpeedMph, BenchTargets.TopSpeedTolerance(mode));
        _report.Note(name + " reverse top speed", "world units/s", car.WorldSpeed);
        WriteMeterGap(name + " reverse top speed", car);
        float redline = car.Profile.TransmissionDefinition.RedlineRpm;
        _report.AtLeast(name + " reverse top speed", "rpm / redline", car.EngineRpm / redline, 0.8f);
        _report.AtMost(name + " reverse top speed", "rpm / redline", car.EngineRpm / redline, 0.95f);
    }

    public void RunTurns(int carIndex, VehicleDrivingMode mode)
    {
        string name = Name(carIndex, mode);
        RunSteadiness(name + " straight 30 s", carIndex, mode);
        float[] entries = [.. BenchTargets.TurnEntryMph, BenchTargets.Cars[carIndex].TopSpeedMph];
        for (int entry = 0; entry < entries.Length; entry++)
        {
            float entryMph = entries[entry];
            string at = $"{name} turn {entryMph.ToString("0", CultureInfo.InvariantCulture)}";
            if (mode == VehicleDrivingMode.Arcade)
            {
                RunArcadeTurn(at, carIndex, entryMph);
            }
            else
            {
                for (int index = 0; index < BenchTargets.SimulationTurnLocks.Length; index++)
                {
                    RunSimulationTurn(
                        $"{at} lock {BenchTargets.SimulationTurnLocks[index].ToString("0.0", CultureInfo.InvariantCulture)}",
                        carIndex,
                        entryMph,
                        index);
                }
            }
        }

        BenchCar parked = CreateOnPlain(carIndex, mode);
        Vector3 heading = parked.Forward;
        for (int frame = 0; frame < 120; frame++)
        {
            parked.Step(0f, 1f);
        }

        _report.AtMost(name + " parked", "heading change deg", MathF.Abs(HeadingChange(heading, parked.Forward)) * 180f / MathF.PI, 0.01f);

        BenchCar reversing = CreateOnPlain(carIndex, mode);
        for (int frame = 0; frame < 180; frame++)
        {
            reversing.Step(-1f, 0f);
        }

        float reverseRate = 0f;
        for (int frame = 0; frame < 60; frame++)
        {
            heading = reversing.Forward;
            reversing.Step(-1f, 1f);
            reverseRate = HeadingChange(heading, reversing.Forward) / Frame;
        }

        // Forward, this lock turns left (a positive rate).
        _report.AtMost(name + " reverse turn", "rate rad/s", reverseRate, -0.05f);
        if (mode == VehicleDrivingMode.Arcade)
        {
            _report.Near(name + " reverse turn", "rate rad/s", reverseRate, -0.75f * BenchTargets.TurnRate, 0.05f);
        }
    }

    public void RunGuardRails(int carIndex, VehicleDrivingMode mode)
    {
        foreach (float angle in new[] { 20f, 50f, 90f })
        {
            string at = $"{Name(carIndex, mode)} rail {angle.ToString("0", CultureInfo.InvariantCulture)} deg";
            float radians = MathHelper.ToRadians(angle);
            Vector3 heading = Vector3.Transform(Vector3.Forward, Quaternion.CreateFromAxisAngle(Vector3.Up, radians));
            Vector3 side = Vector3.Cross(Vector3.Up, Vector3.Forward);
            float runUp = 1500f;
            Vector3 start = (side * (2000f - (runUp * MathF.Sin(radians)))) + (Vector3.Backward * runUp * 0.5f * MathF.Cos(radians));
            var car = new BenchCar(carIndex, mode, _plain, start, heading);
            float railOffset = 2000f - GuardRailInset;
            float speed = 0f;
            int frames = 0;
            while (car.OuterCornerOffset(out _) < railOffset - 1.5f && frames++ < 60 * 90)
            {
                speed = car.WorldMph;
                car.Step(1f, 0f);
            }

            _report.Note(at, "speed before mph", speed);
            float outermost = 0f;
            float maximumPenetration = 0f;
            Vector3 lateStart = car.Position;
            for (int frame = 0; frame < 60; frame++)
            {
                lateStart = frame == 45 ? car.Position : lateStart;
                car.Step(1f, 0f);
                outermost = car.OuterCornerOffset(out _);
                maximumPenetration = MathF.Max(maximumPenetration, outermost - railOffset);
                if (frame == 5 && angle >= 45f)
                {
                    _report.AtMost(at, "speed after 0.1 s mph", car.WorldMph, 3f);
                }

                if (frame == 14)
                {
                    _report.Note(at, "speed after 0.25 s mph", car.WorldMph);
                }
            }

            _report.AtMost(at, "past the rail units", maximumPenetration, 0.05f);
            if (angle < 45f)
            {
                // The rail is on the left: does the car leave it when the player steers to the right?
                var leaving = new BenchCar(carIndex, mode, _plain, car.Position, car.Forward);
                for (int frame = 0; frame < 120; frame++)
                {
                    leaving.Step(1f, -1f);
                }

                _report.Note(at, "off the rail after 2 s units", railOffset - leaving.OuterCornerOffset(out _));
            }

            if (angle >= 45f)
            {
                // Over a quarter of a second: a car that pushes on the rail is set back by a few hundredths of a unit in one frame.
                float lateMph = Vector3.Distance(lateStart, car.Position) / (15f * Frame) / BenchTargets.UnitsPerSecondPerMph;
                _report.AtMost(at, "speed after 1 s mph", lateMph, 3f);
            }
            else
            {
                _report.AtMost(at, "speed after 1 s mph", car.WorldMph, speed * 0.98f);
                _report.AtLeast(at, "speed after 1 s mph", car.WorldMph, 3f);
            }

            // The car brakes first: the way back counts from the moment it reverses.
            for (int frame = 0; frame < 600 && car.MeterSpeed >= 0f; frame++)
            {
                car.Step(-1f, 0f);
            }

            Vector3 stoppedAt = car.Position;
            for (int frame = 0; frame < 180; frame++)
            {
                car.Step(-1f, 0f);
            }

            _report.AtLeast(at, "backed away units", Vector3.Distance(stoppedAt, car.Position), 5f);
        }
    }

    /// <summary>The slide along a rail against the original: both sides, three frame rates, then in reverse and with the wheel held into the rail.</summary>
    public void RunRailSlides(int carIndex, VehicleDrivingMode mode)
    {
        float tolerance = BenchTargets.RailSpeedTolerance;
        float noseTolerance = BenchTargets.RailNoseTolerance(mode);
        foreach (RailHit hit in BenchTargets.RailHits)
        {
            string at = $"{Name(carIndex, mode)} hit {hit.Mph:0}/{hit.Degrees:0}";
            RailSlide left = Slide(carIndex, mode, hit.Mph, hit.Degrees, 1, 60);
            _report.Near(at, "mph after 1 s", left.MphAfter1Second, hit.MphAfter1Second[carIndex], tolerance);
            _report.Near(at, "mph after 2 s", left.MphAfter2Seconds, hit.MphAfter2Seconds[carIndex], tolerance);
            _report.AtLeast(at, "nose deg after 2 s", left.Nose, hit.NoseAfter2Seconds - noseTolerance);
            _report.AtMost(at, "nose deg after 2 s", left.Nose, hit.NoseAfter2Seconds + noseTolerance);
            WriteSlide(at, left);
            RailSlide right = Slide(carIndex, mode, hit.Mph, hit.Degrees, -1, 60);
            _report.Near(at + " right", "mph after 2 s", right.MphAfter2Seconds, left.MphAfter2Seconds, 0.02f);
            WriteSlide(at + " right", right);
            foreach (int cadence in new[] { 30, 144 })
            {
                RailSlide other = Slide(carIndex, mode, hit.Mph, hit.Degrees, 1, cadence);
                _report.Near($"{at} {cadence} fps", "mph after 2 s", other.MphAfter2Seconds, left.MphAfter2Seconds, 0.08f);
                WriteSlide($"{at} {cadence} fps", other);
            }
        }

        foreach (float mph in new[] { 100f, 240f })
        {
            foreach (int side in new[] { 1, -1 })
            {
                string at = $"{Name(carIndex, mode)} hit {mph:0}/45{(side < 0 ? " right" : string.Empty)}";
                RailSlide stop = Slide(carIndex, mode, mph, 45f, side, 60);
                _report.AtMost(at, "mph after 1 s", stop.MphAfter1Second, 3f);
                WriteSlide(at, stop);
            }
        }

        foreach (float degrees in new[] { 5f, 20f })
        {
            foreach (int side in new[] { 1, -1 })
            {
                // Not the original, whose nose turns further away from the road until the car stops (ADR-0053).
                string at = $"{Name(carIndex, mode)} reverse 100/{degrees:0}{(side < 0 ? " right" : string.Empty)}";
                RailSlide back = Slide(carIndex, mode, -100f, degrees, side, 60);
                _report.AtLeast(at, "mph after 1 s", back.MphAfter1Second, 25f);
                _report.AtLeast(at, "mph after 2 s", back.MphAfter2Seconds, back.MphAfter1Second);
                _report.AtLeast(at, "off the rail units", back.Gap, 0.1f);
                WriteSlide(at, back);
            }
        }

        RailSlide held = Slide(carIndex, mode, 100f, 20f, 1, 60, 0.5f);
        string pushing = $"{Name(carIndex, mode)} steered into the rail";
        _report.AtLeast(pushing, "mph after 2 s", held.MphAfter2Seconds, 10f);
        _report.AtMost(pushing, "past the rail units", held.PastRail, 0.05f);
    }

    /// <summary>
    /// The steering must not depend on the rails away from them: a turn on an open road at two locks and on both sides, then the
    /// same turn by a car that hit a rail two seconds before.
    /// </summary>
    public void RunOpenRoadSteering(int carIndex, VehicleDrivingMode mode)
    {
        float[] locks = [0.45f, 1f];
        for (int index = 0; index < locks.Length; index++)
        {
            foreach (int side in new[] { 1, -1 })
            {
                string at = $"{Name(carIndex, mode)} open road {(side * locks[index]).ToString("0.00", CultureInfo.InvariantCulture)}";
                BenchCar car = CreateOnPlain(carIndex, mode);
                for (int frame = 0; frame < 180; frame++)
                {
                    car.Step(1f, 0f);
                }

                float[] target = mode == VehicleDrivingMode.Arcade
                    ? [BenchTargets.OpenRoadHeading[0] * locks[index], BenchTargets.OpenRoadHeading[1] * locks[index]]
                    : BenchTargets.SimulationOpenRoadHeading[carIndex][index];
                float heading = Turn(car, 0.65f, side * locks[index], 30);
                _report.Near(at, "heading deg at 0.5 s", side * heading, target[0], 0.03f);
                heading += Turn(car, 0.65f, side * locks[index], 60);
                _report.Near(at, "heading deg at 1.5 s", side * heading, target[1], 0.03f);
            }
        }

        foreach (int side in new[] { 1, -1 })
        {
            // Toward the rail it hit, then away from it.
            string at = $"{Name(carIndex, mode)} after a rail {(side > 0 ? "toward" : "away")}";
            BenchCar car = CreateBeforeRail(carIndex, mode, 100f, 20f, 1, 60);
            for (int frame = 0; frame < 120; frame++)
            {
                car.Step(1f, 0f);
            }

            BenchCar free = CreateOnPlain(carIndex, mode);
            while (free.WorldMph < car.WorldMph && free.Time < 60f)
            {
                free.Step(1f, 0f);
            }

            float heading = Turn(car, 1f, side, 20);
            _report.AtLeast(at, "off the rail units", 2000f - GuardRailInset - car.OuterCornerOffset(out _), 0.1f);
            _report.Near(at, "heading deg in 0.33 s", heading, Turn(free, 1f, side, 20), 0.05f);
        }
    }

    /// <summary>
    /// The turn of the car profile audit of the game, which meets a rail while the steering is held: the rail must turn the car
    /// back, as in the original, and not pin it.
    /// </summary>
    public void RunAuditTurn(BenchTrack track, int carIndex, VehicleDrivingMode mode)
    {
        foreach (int side in new[] { 1, -1 })
        {
            string at = $"{Name(carIndex, mode)} audit turn{(side < 0 ? " right" : string.Empty)}";
            var car = new BenchCar(carIndex, mode, track, track.Layout!.PlayerStartPose.Position, track.Layout.PlayerStartPose.Forward);
            for (int frame = 0; frame < 180; frame++)
            {
                car.Step(1f, 0f);
            }

            float heading = 0f;
            float largest = 0f;
            float closest = float.MaxValue;
            for (int frame = 0; frame < 105; frame++)
            {
                heading += Turn(car, 0.65f, 0.45f * side, 1);
                largest = MathF.Max(largest, side * heading);
                float outer = car.OuterCornerOffset(out RaceTrackSurfaceSample road);
                closest = MathF.Min(closest, road.HalfWidth - GuardRailInset - outer);
            }

            _report.AtMost(at, "closest to the rail units", closest, 0.1f);
            if (side > 0)
            {
                float target = BenchTargets.AuditTurnHeading[carIndex];
                float tolerance = BenchTargets.AuditTurnTolerance(mode);
                _report.AtLeast(at, "largest heading deg", largest, target - tolerance);
                _report.AtMost(at, "largest heading deg", largest, target + tolerance);
            }
            else
            {
                _report.Note(at, "largest heading deg", largest);
            }

            _report.AtMost(at, "last heading deg", side * heading, 15f);
            _report.AtLeast(at, "world mph at the end", car.WorldMph, 20f);
        }
    }

    /// <summary>The heading change over some frames, in degrees, positive to the left.</summary>
    private static float Turn(BenchCar car, float throttle, float steering, int frames)
    {
        float heading = 0f;
        for (int frame = 0; frame < frames; frame++)
        {
            Vector3 before = car.Forward;
            car.Step(throttle, steering);
            heading += HeadingChange(before, car.Forward);
        }

        return MathHelper.ToDegrees(heading);
    }

    /// <summary>A car on the plain, just before it hits a rail at a speed and an angle.</summary>
    private BenchCar CreateBeforeRail(int carIndex, VehicleDrivingMode mode, float mph, float degrees, int side, int cadence)
    {
        float direction = MathF.Sign(mph);
        float frame = 1f / cadence;
        float radians = MathHelper.ToRadians(degrees);
        Vector3 left = Vector3.Cross(Vector3.Up, Vector3.Forward);
        Vector3 travel = Vector3.Transform(Vector3.Forward, Quaternion.CreateFromAxisAngle(Vector3.Up, radians * side));

        // The way the car needs to reach this speed puts the start of the hit at the right distance of the rail.
        var measure = new BenchCar(carIndex, mode, _plain, Vector3.Zero, travel * direction);
        while (measure.WorldMph < MathF.Abs(mph) && measure.Time < 60f)
        {
            measure.Step(direction, 0f, frame);
        }

        float extent = (MathF.Cos(radians) * RacingGame.Gameplay.Entities.RaceCarEntityFactory.CollisionWidth * 0.5f)
            + (MathF.Sin(radians) * RacingGame.Gameplay.Entities.RaceCarEntityFactory.CollisionLength * 0.5f);
        const float railOffset = 2000f - GuardRailInset;
        Vector3 start = left * (side * (railOffset - 0.06f - extent - (measure.Distance * MathF.Sin(radians))));
        var car = new BenchCar(carIndex, mode, _plain, start, travel * direction);
        while (car.Distance < measure.Distance - 0.001f)
        {
            car.Step(direction, 0f, frame);
        }

        return car;
    }

    private readonly record struct RailSlide(float MphAfter1Second, float MphAfter2Seconds, float Nose, float Gap, float PastRail, int Wobbles, float LargestStep);

    private void WriteSlide(string at, RailSlide slide)
    {
        _report.AtMost(at, "past the rail units", slide.PastRail, 0.05f);
        _report.AtMost(at, "wobbles", slide.Wobbles, 2f);
        _report.AtMost(at, "largest jump units", slide.LargestStep, 0.02f);
    }

    /// <param name="mph">The speed at the contact, negative in reverse.</param>
    /// <param name="side">1 for the left rail, -1 for the right one.</param>
    /// <param name="steeringIntoRail">The share of the lock held toward the rail after the contact.</param>
    private RailSlide Slide(int carIndex, VehicleDrivingMode mode, float mph, float degrees, int side, int cadence, float steeringIntoRail = 0f)
    {
        float direction = MathF.Sign(mph);
        float frame = 1f / cadence;
        Vector3 left = Vector3.Cross(Vector3.Up, Vector3.Forward);
        const float railOffset = 2000f - GuardRailInset;
        BenchCar car = CreateBeforeRail(carIndex, mode, mph, degrees, side, cadence);

        float past = float.MinValue;
        float after1Second = 0f;
        float largestStep = 0f;
        int wobbles = 0;
        int turning = 0;
        float lastLateral = side * Vector3.Dot(car.Position, left);
        for (int index = 1; index <= cadence * 2; index++)
        {
            Vector3 before = car.Forward;
            float speedBefore = MathF.Abs(car.MeterSpeed);
            car.Step(direction, steeringIntoRail * side, frame);
            past = MathF.Max(past, car.OuterCornerOffset(out _) - railOffset);
            after1Second = index == cadence ? car.WorldMph : after1Second;

            // A set-back larger than the way the car can cover sideways in the frame would show as a jump.
            float lateral = side * Vector3.Dot(car.Position, left);
            float nose = MathF.Abs(Vector3.Dot(car.Forward, left)) + MathF.Abs(HeadingChange(before, car.Forward));
            float turnedExtent = MathF.Abs(HeadingChange(before, car.Forward)) * 3.1f;
            largestStep = MathF.Max(largestStep, (lastLateral - lateral) - (speedBefore * frame * nose) - turnedExtent);
            lastLateral = lateral;

            float change = HeadingChange(before, car.Forward);
            if (MathF.Abs(change) > 0.0005f)
            {
                int sign = MathF.Sign(change);
                wobbles += turning != 0 && sign != turning ? 1 : 0;
                turning = sign;
            }
        }

        float noseAngle = MathHelper.ToDegrees(MathF.Asin(Math.Clamp(side * Vector3.Dot(car.Forward, left), -1f, 1f)));
        return new RailSlide(after1Second, car.WorldMph, noseAngle, railOffset - car.OuterCornerOffset(out _), past, wobbles, largestStep);
    }

    public void RunCadences(int carIndex, VehicleDrivingMode mode)
    {
        RunLongFrame(carIndex, mode);
        (float Mph, float Units, float BrakeUnits) reference = RunCadence(carIndex, mode, 60);
        foreach (int cadence in new[] { 30, 144 })
        {
            (float Mph, float Units, float BrakeUnits) run = RunCadence(carIndex, mode, cadence);
            string at = $"{Name(carIndex, mode)} at {cadence} fps";
            _report.Near(at, "mph after 10 s", run.Mph, reference.Mph, BenchTargets.CadenceTolerance);
            _report.Near(at, "units after 10 s", run.Units, reference.Units, BenchTargets.CadenceTolerance);
            _report.Near(at, "units braking 2 s", run.BrakeUnits, reference.BrakeUnits, BenchTargets.CadenceTolerance);
        }
    }

    /// <summary>Drives over the end of a track and over its start, in both directions, and asks for steady progress.</summary>
    public void RunStartLine(BenchTrack track, int carIndex, VehicleDrivingMode mode)
    {
        foreach (int direction in new[] { 1, -1 })
        {
            string at = $"{Name(carIndex, mode)} {track.Name} {(direction > 0 ? "onward" : "backward")}";
            int startIndex = track.WrapIndex(direction > 0 ? track.Centers.Count - 20 : 20);
            RaceTrackSurfaceSample road = track.Sample(track.Centers[startIndex]);
            var car = new BenchCar(carIndex, mode, track, track.Centers[startIndex], road.Forward * direction);
            var pilot = new Autopilot(car, direction);
            float slowestAfterLaunch = float.MaxValue;
            float fastest = 0f;
            float largestJump = 0f;
            for (int frame = 0; frame < 60 * 12; frame++)
            {
                car.Step(Autopilot.HoldSpeed(car, 80f), pilot.Steering(14f));
                if (car.Time > 4f)
                {
                    slowestAfterLaunch = MathF.Min(slowestAfterLaunch, car.WorldMph);
                }

                fastest = MathF.Max(fastest, car.WorldMph);

                largestJump = MathF.Max(largestJump, car.WorldSpeed / MathF.Max(MathF.Abs(car.MeterSpeed), 1f));
            }

            int reached = track.Sample(car.Position).SegmentIndex;
            int half = track.Centers.Count / 2;
            float past = direction > 0
                ? (reached < half ? reached : reached - track.Centers.Count)
                : (reached > half ? track.Centers.Count - reached : -reached);
            _report.AtLeast(at, "points past the line", past, 5f);
            _report.AtLeast(at, "slowest / fastest", slowestAfterLaunch / fastest, 0.6f);
            _report.AtMost(at, "largest jump / speed", largestJump, 1.35f);
        }
    }

    /// <summary>Leaves the car alone at 20 places of a track, slopes and banked bends included: it must stay where it settles.</summary>
    public void RunParked(BenchTrack track, int carIndex, VehicleDrivingMode mode)
    {
        float farthest = 0f;
        for (int place = 0; place < 20; place++)
        {
            int point = place * track.Centers.Count / 20;
            var car = new BenchCar(carIndex, mode, track, track.Centers[point], track.Sample(track.Centers[point]).Forward);
            for (int frame = 0; frame < 120; frame++)
            {
                car.Step(0f, 0f);
            }

            Vector3 settled = car.Position;
            for (int frame = 0; frame < 600; frame++)
            {
                car.Step(0f, 0f);
            }

            farthest = MathF.Max(farthest, Vector3.Distance(settled, car.Position));
        }

        _report.AtMost($"{Name(carIndex, mode)} {track.Name} parked", "units in 10 s", farthest, 0.02f);
    }

    /// <summary>
    /// Writes a digest of 10000 road samples of a track, all more than 40 points away from its first point: a change to the
    /// start line must keep it, and so must any change that claims to keep the surface.
    /// </summary>
    public void WriteSurfaceDigest(BenchTrack track)
    {
        var random = new Random(1);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int index = 0; index < 10000; index++)
        {
            int point = random.Next(40, track.Centers.Count - 41);
            Vector3 center = Vector3.Lerp(track.Centers[point], track.Centers[point + 1], random.NextSingle());
            Vector3 offset = new((random.NextSingle() - 0.5f) * 16f, (random.NextSingle() - 0.5f) * 4f, (random.NextSingle() - 0.5f) * 16f);
            int hint = (index & 1) == 0 ? point + random.Next(-3, 4) : -1;
            track.Physics.TrySampleSurface(center + offset, hint, out RaceTrackSurfaceSample sample);
            hash.AppendData(MemoryMarshal.AsBytes(new ReadOnlySpan<Vector3>([sample.Center, sample.Forward, sample.Up, sample.Right, sample.SupportPoint])));
            hash.AppendData(MemoryMarshal.AsBytes(new ReadOnlySpan<float>([sample.HalfWidth, sample.LateralOffset, sample.DistanceSquared, sample.SegmentIndex])));
        }

        _report.Text($"{track.Name} surface", $"{track.Centers.Count} points, 10000 samples {Convert.ToHexString(hash.GetHashAndReset(), 0, 8)}");
    }

    /// <summary>
    /// Drives a whole race from the grid, with the checkpoints and the lap count of the game. Every frame looks at the rails
    /// and at the height of the car over the road.
    /// </summary>
    public void RunRace(BenchTrack track, int trackIndex, int carIndex, VehicleDrivingMode mode)
    {
        const float maximumSecondsWithoutProgress = 6f;
        string at = $"{Name(carIndex, mode)} {track.Name}";
        RaceTrackLayout layout = track.Layout!;
        RaceDriver.Ability ability = RaceDriver.Measure(_plain, carIndex, mode);
        var car = new BenchCar(carIndex, mode, track, layout.PlayerStartPose.Position, layout.PlayerStartPose.Forward);
        RaceDriver driver = RaceDriver.Create(car, ability);

        var race = new RaceGameMode();
        race.Configure(new RaceFrontEndState { SelectedTrackIndex = trackIndex, SelectedCarIndex = carIndex, SelectedDrivingMode = mode });
        RaceCheckpointTriggerComponent[] checkpoints = layout.CheckpointTriggers.Select(trigger => new RaceCheckpointTriggerComponent
        {
            HalfWidth = trigger.HalfWidth,
            HalfHeight = trigger.HalfHeight,
            HalfDepth = trigger.HalfDepth,
            LocalPosition = trigger.Position,
            LocalOrientation = trigger.Orientation,
        }).ToArray();
        race.ConfigureCheckpointCount(checkpoints.Length);
        race.UpdateCountdown(RaceGameMode.CountdownStartSeconds);

        float pastRail = float.MinValue;
        float lowest = float.MaxValue;
        float highest = float.MinValue;
        float fastest = 0f;
        int railFrames = 0;
        float progressTime = 0f;
        int farthest = 0;
        while (!race.IsRaceFinished && car.Time - progressTime < maximumSecondsWithoutProgress)
        {
            Vector3 before = car.Position;
            driver.Step();
            race.UpdateRaceClock(Frame);
            if (checkpoints[race.NextCheckpointIndex].IsTriggered(before, car.Position))
            {
                race.RegisterCheckpointPass();
            }

            float past = car.OuterCornerOffset(out RaceTrackSurfaceSample road) - (road.HalfWidth - GuardRailInset);
            pastRail = MathF.Max(pastRail, past);
            railFrames += past > -0.1f ? 1 : 0;
            float height = Vector3.Dot(car.Position - road.Center, road.Up);
            lowest = MathF.Min(lowest, height);
            highest = MathF.Max(highest, height);
            fastest = MathF.Max(fastest, car.WorldMph);

            // Progress: at least one point of the track forward, whatever the lap.
            int ahead = track.WrapIndex(road.SegmentIndex - farthest);
            if (ahead > 0 && ahead < track.Centers.Count / 2)
            {
                farthest = road.SegmentIndex;
                progressTime = car.Time;
            }
        }

        _report.AtLeast(at, "laps finished", race.CompletedLaps, race.TotalLaps);
        if (!race.IsRaceFinished)
        {
            _report.Text(at, $"stopped at point {farthest} of {track.Centers.Count}, before checkpoint {race.NextCheckpointIndex + 1} of lap {race.CompletedLaps + 1}");
        }

        for (int lap = 0; lap < race.CompletedLapTimesSeconds.Count; lap++)
        {
            _report.Note(at, $"lap {lap + 1} seconds", race.CompletedLapTimesSeconds[lap]);
        }

        _report.Note(at, "best written time seconds", ParseTime(RaceFrontEndCatalog.Highscores[track.Name][0].Time));
        _report.Note(at, "fastest world mph", fastest);
        _report.AtMost(at, "past the rail units", pastRail, 0.05f);
        _report.Note(at, "frames near a rail", railFrames);
        _report.Note(at, "lowest over the road", lowest);
        _report.Note(at, "highest over the road", highest);
    }

    private static float ParseTime(string time)
    {
        string[] parts = time.Split(':');
        return (int.Parse(parts[0], CultureInfo.InvariantCulture) * 60) + float.Parse(parts[1], CultureInfo.InvariantCulture);
    }

    /// <summary>One frame of half a second, 20 units before a guard rail at full speed.</summary>
    private void RunLongFrame(int carIndex, VehicleDrivingMode mode)
    {
        string at = $"{Name(carIndex, mode)} 0.5 s frame";
        Vector3 side = Vector3.Cross(Vector3.Up, Vector3.Forward);
        var car = new BenchCar(carIndex, mode, _plain, side * 500f, side);
        float railOffset = 2000f - GuardRailInset;
        while (car.OuterCornerOffset(out _) < railOffset - 20f && car.Time < 90f)
        {
            car.Step(1f, 0f);
        }

        _report.Note(at, "speed before mph", car.WorldMph);
        car.Step(1f, 0f, 0.5f);
        _report.AtMost(at, "past the rail units", car.OuterCornerOffset(out _) - railOffset, 0.05f);
        _report.AtMost(at, "shown mph after", car.MeterMph, 3f);
    }

    private (float Mph, float Units, float BrakeUnits) RunCadence(int carIndex, VehicleDrivingMode mode, int cadence)
    {
        BenchCar car = CreateOnPlain(carIndex, mode);
        for (int frame = 0; frame < cadence * 10; frame++)
        {
            car.Step(1f, 0f, 1f / cadence);
        }

        float mph = car.WorldMph;
        float units = car.Distance;
        for (int frame = 0; frame < cadence * 2; frame++)
        {
            car.Step(-1f, 0f, 1f / cadence);
        }

        return (mph, units, car.Distance - units);
    }

    private void RunArcadeTurn(string at, int carIndex, float entryMph)
    {
        BenchCar car = CreateOnPlain(carIndex, VehicleDrivingMode.Arcade);
        Accelerate(car, 40f, entryMph);
        // The force of the launch outlives the throttle: let the speed settle first.
        for (int frame = 0; frame < 180; frame++)
        {
            car.Step(HoldThrottle(car, entryMph), 0f);
        }

        float rateAtQuarter = 0f;
        float rateAtHalf = 0f;
        float startDistance = 0f;
        float startTime = 0f;
        float heading = 0f;
        for (int frame = 1; frame <= 180; frame++)
        {
            Vector3 before = car.Forward;
            car.Step(HoldThrottle(car, entryMph), 1f);
            float change = HeadingChange(before, car.Forward);
            rateAtQuarter = frame == 15 ? change / Frame : rateAtQuarter;
            rateAtHalf = frame == 30 ? change / Frame : rateAtHalf;
            if (frame == 120)
            {
                startDistance = car.Distance;
                startTime = car.Time;
                heading = 0f;
            }
            else if (frame > 120)
            {
                heading += change;
            }
        }

        float rate = heading / (car.Time - startTime);
        float speed = (car.Distance - startDistance) / (car.Time - startTime);
        _report.Near(at, "rate at 0.25 s rad/s", rateAtQuarter, BenchTargets.TurnRateAtQuarterSecond, 0.10f);
        _report.Near(at, "rate at 0.50 s rad/s", rateAtHalf, BenchTargets.TurnRateAtHalfSecond, 0.10f);
        _report.Near(at, "rate rad/s", rate, BenchTargets.TurnRate, 0.05f);
        _report.Near(at, "radius units", speed / rate, entryMph * BenchTargets.UnitsPerSecondPerMph / BenchTargets.TurnRate, 0.05f);
    }

    /// <summary>A short touch of the steering at speed, then 30 seconds of full throttle: the car must keep one heading.</summary>
    private void RunSteadiness(string at, int carIndex, VehicleDrivingMode mode)
    {
        BenchCar car = CreateOnPlain(carIndex, mode);
        Accelerate(car, 10f);
        for (int frame = 0; frame < 15; frame++)
        {
            car.Step(1f, 0.1f);
        }

        float heading = 0f;
        float lowest = float.MaxValue;
        float highest = float.MinValue;
        for (int frame = 0; frame < 60 * 30; frame++)
        {
            Vector3 before = car.Forward;
            car.Step(1f, 0f);
            heading += HeadingChange(before, car.Forward) * 180f / MathF.PI;
            if (frame >= 120)
            {
                lowest = MathF.Min(lowest, heading);
                highest = MathF.Max(highest, heading);
            }
        }

        _report.AtMost(at, "heading range deg", highest - lowest, 0.1f);
    }

    private static float HoldThrottle(BenchCar car, float mph) => Math.Clamp((mph - car.MeterMph) * 0.2f, -1f, 1f);

    // The path does not depend on the speed scale when forces follow it, so the window is a distance and not a time.
    private void RunSimulationTurn(string at, int carIndex, float entryMph, int lockIndex)
    {
        float steering = BenchTargets.SimulationTurnLocks[lockIndex];
        BenchCar car = CreateOnPlain(carIndex, VehicleDrivingMode.Simulation);
        Accelerate(car, 60f, entryMph * 0.995f);
        float entered = car.Distance;
        float heading = 0f;
        float mph = 0f;
        int samples = 0;
        while (car.Distance - entered < 60f && car.Time < 120f && (samples == 0 || car.WorldMph > 1f))
        {
            Vector3 before = car.Forward;
            float distanceBefore = car.Distance;
            car.Step(car.MeterMph < entryMph ? 1f : 0f, steering);
            if (distanceBefore - entered >= 20f)
            {
                heading += HeadingChange(before, car.Forward) / (car.Distance - distanceBefore);
                mph += car.MeterMph;
                samples++;
            }
        }

        _report.Note(at, "mph in the turn", mph / samples);
        _report.Near(at, "radius units", samples / heading, BenchTargets.SimulationRadiusAt(carIndex, lockIndex, mph / samples), BenchTargets.SimulationTurnRadiusTolerance);
    }

    private void WriteLaunch(string at, BenchCar car, float throttle, LaunchPoint[] targets, float judgedFrom, float speedTolerance, float distanceTolerance)
    {
        float largestGap = 0f;
        foreach (LaunchPoint target in targets)
        {
            int frames = (int)MathF.Round((target.Seconds - car.Time) * 60f);
            for (int frame = 0; frame < frames; frame++)
            {
                car.Step(throttle, 0f);
                if (car.Time > 1f)
                {
                    largestGap = MathF.Max(largestGap, MeterGap(car));
                }
            }

            string seconds = target.Seconds.ToString("0", CultureInfo.InvariantCulture) + " s";
            if (target.Seconds >= judgedFrom)
            {
                _report.Near(at, "world mph at " + seconds, car.WorldMph, target.Mph, speedTolerance);
                _report.Near(at, "units at " + seconds, car.Distance, target.Units, distanceTolerance);
            }
            else
            {
                _report.Note(at, "world mph at " + seconds, car.WorldMph);
                _report.Note(at, "units at " + seconds, car.Distance);
            }

            _report.Note(at, "shown mph at " + seconds, car.MeterMph);
        }

        _report.AtMost(at, "shown/world gap", largestGap, BenchTargets.MeterTolerance);
    }

    private void WriteSlowdown(string at, BenchCar car, float throttle, SlowdownPoint[] targets, float tolerance, bool judged)
    {
        float from = car.WorldSpeed;
        float startTime = car.Time;
        float startDistance = car.Distance;
        foreach (SlowdownPoint target in targets)
        {
            string to = $"to {target.Fraction.ToString("0%", CultureInfo.InvariantCulture)}";
            float limit = from * target.Fraction;
            float speedBefore = car.WorldSpeed;
            while (car.WorldSpeed > limit && car.Time - startTime < 60f)
            {
                speedBefore = car.WorldSpeed;
                car.Step(throttle, 0f);
            }

            // The moment inside the last frame.
            float excess = speedBefore > car.WorldSpeed ? (limit - car.WorldSpeed) / (speedBefore - car.WorldSpeed) : 0f;
            float seconds = car.Time - startTime - (excess * Frame);
            float units = car.Distance - startDistance - (excess * Frame * car.WorldSpeed);
            if (judged)
            {
                _report.Near(at, "seconds " + to, seconds, target.Seconds, tolerance);
                _report.Near(at, "units " + to, units, target.Units, tolerance);
            }
            else
            {
                _report.Note(at, "seconds " + to, seconds);
                _report.Note(at, "units " + to, units);
            }
        }
    }

    private void WriteMeterGap(string at, BenchCar car)
    {
        _report.Note(at, "shown mph", car.MeterMph);
        _report.AtMost(at, "shown/world gap", MeterGap(car), BenchTargets.MeterTolerance);
    }

    private static float MeterGap(BenchCar car) => MathF.Abs(car.MeterMph - car.WorldMph) / MathF.Max(car.WorldMph, 0.001f);

    private static void Accelerate(BenchCar car, float seconds, float untilMph = float.MaxValue)
    {
        float end = car.Time + seconds;
        while (car.Time < end && car.MeterMph < untilMph)
        {
            car.Step(1f, 0f);
        }
    }

    private BenchCar CreateOnPlain(int carIndex, VehicleDrivingMode mode, float start = 2900f)
    {
        return new BenchCar(carIndex, mode, _plain, new Vector3(0f, 0f, start), Vector3.Forward);
    }

    private static float HeadingChange(Vector3 from, Vector3 to)
    {
        return MathF.Atan2(Vector3.Cross(from, to).Y, Vector3.Dot(from, to));
    }

    private static string Name(int carIndex, VehicleDrivingMode mode)
    {
        return $"{(mode == VehicleDrivingMode.Arcade ? "arcade" : "sim")} car-{carIndex + 1}";
    }
}
