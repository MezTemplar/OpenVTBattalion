using System;

namespace OpenVTBattalion.Simulation;

public readonly record struct DrivingCommand(double Accelerator, double Brake, double Steering, int Shift = 0,
    int? SelectedGear = null);

public readonly record struct MovementState(
    double X = 0, double Z = 0, double Speed = 0, double Heading = 0,
    double TurnRate = 0, int Gear = 0, bool ChangingDirection = false);

public sealed record MovementTuning
{
    public double TorqueRating { get; init; } = 10;
    public double Mass { get; init; } = 10;
    public double PullRatio => TorqueRating / Mass;
    public double Acceleration { get; init; } = 1;
    public double Braking { get; init; } = 6;
    public double Resistance { get; init; } = 0.25;
    public double DownshiftSlowing { get; init; } = 3;
    public double RestTurnRate { get; init; } = 15;
    public double FastTurnRate { get; init; } = 5;
    public double TurnResponse { get; init; } = 30;
    public double StoppedThreshold { get; init; } = 0.05;
    public double ReverseLimit { get; init; } = 15 / 3.6;
    public double FirstLimit { get; init; } = 10 / 3.6;
    public double SecondLimit { get; init; } = 20 / 3.6;
    public double ThirdLimit { get; init; } = 35 / 3.6;
    public double FourthLimit { get; init; } = 50 / 3.6;
    public double FifthLimit { get; init; } = 100 / 3.6;

    public double SpeedLimit(int gear) => Math.Sqrt(PullRatio) * (gear switch
    {
        -1 => ReverseLimit, 0 => 0, 1 => FirstLimit, 2 => SecondLimit,
        3 => ThirdLimit, 4 => FourthLimit, 5 => FifthLimit,
        _ => throw new ArgumentOutOfRangeException(nameof(gear))
    });

    public void Validate()
    {
        if (TorqueRating > 20) throw new ArgumentOutOfRangeException(nameof(TorqueRating));
        foreach (double value in new[] { TorqueRating, Mass, PullRatio, Acceleration, Braking, Resistance, DownshiftSlowing,
            RestTurnRate, FastTurnRate, TurnResponse, StoppedThreshold, ReverseLimit,
            FirstLimit, SecondLimit, ThirdLimit, FourthLimit, FifthLimit })
            if (!double.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Movement tuning must be finite and positive.");
        if (FirstLimit > SecondLimit || SecondLimit > ThirdLimit || ThirdLimit > FourthLimit || FourthLimit > FifthLimit)
            throw new ArgumentException("Forward gear limits must be nondecreasing.");
    }
}

public readonly record struct GroundGrade(double Degrees, double Gravity = 9.8)
{
    public void Validate()
    {
        if (!double.IsFinite(Degrees) || Math.Abs(Degrees) >= 90 ||
            !double.IsFinite(Gravity) || Gravity <= 0)
            throw new ArgumentOutOfRangeException(nameof(GroundGrade), "Grade must be finite and below vertical; gravity must be finite and positive.");
    }
}

public readonly record struct MovementStep(MovementState State, string? ShiftFeedback, double GroundTravel = 0);

public static class MovementModel
{
    private static readonly (double Ratio, double Multiplier)[][] TorqueCurves =
    {
        new[] { (0.0, 0.90), (0.50, 0.75), (1.0, 0.55) },
        Array.Empty<(double, double)>(),
        new[] { (0.0, 0.90), (0.50, 0.72), (1.0, 0.53) },
        new[] { (0.0, 0.35), (0.15, 0.40), (0.50, 0.70), (1.0, 0.70) },
        new[] { (0.0, 0.0), (0.20, 0.0), (0.40, 0.50), (0.57, 0.96), (1.0, 0.96) },
        new[] { (0.0, 0.0), (0.15, 0.0), (0.40, 0.45), (0.60, 0.72), (0.70, 0.78), (1.0, 0.78) },
        new[] { (0.0, 0.0), (0.18, 0.0), (0.30, 0.45), (0.40, 1.15), (0.50, 2.00), (1.0, 2.00) }
    };

    public static MovementStep Step(MovementState state, DrivingCommand command, MovementTuning tuning, double delta,
        GroundGrade? ground = null)
    {
        if (!double.IsFinite(delta) || delta <= 0)
            throw new ArgumentOutOfRangeException(nameof(delta));
        if (!double.IsFinite(command.Accelerator) || command.Accelerator is < 0 or > 1 ||
            !double.IsFinite(command.Brake) || command.Brake is < 0 or > 1 ||
            !double.IsFinite(command.Steering) || command.Steering is < -1 or > 1 || command.Shift is < -1 or > 1 ||
            command.SelectedGear is < -1 or > 5 || (command.SelectedGear.HasValue && command.Shift != 0))
            throw new ArgumentOutOfRangeException(nameof(command));
        if (!double.IsFinite(state.X) || !double.IsFinite(state.Z) || !double.IsFinite(state.Speed) ||
            !double.IsFinite(state.Heading) || !double.IsFinite(state.TurnRate))
            throw new ArgumentOutOfRangeException(nameof(state));
        _ = tuning.SpeedLimit(state.Gear);
        ground?.Validate();

        int gear = command.SelectedGear ?? state.Gear;
        string? feedback = null;
        if (command.Shift != 0)
        {
            int requested = gear + command.Shift;
            if (requested is < -1 or > 5)
                feedback = "Gear range endpoint";
            else
                gear = requested;
        }

        if (gear * state.Speed < 0)
        {
            double degrees = ground?.Degrees ?? 0;
            double uphill = Math.Max(0, Math.Sign(state.Speed) * degrees);
            double gravity = (ground?.Gravity ?? 0) * Math.Sin(uphill * Math.PI / 180);
            double slowing = Math.Max(6, command.Brake * tuning.Braking) + gravity + SteepSlowing(uphill);
            double stopTime = Math.Abs(state.Speed) / slowing;
            bool driveThrough = command.Accelerator > 0 && command.Brake == 0 && stopTime < delta;
            double duration = driveThrough ? stopTime : delta;
            var (remainingSpeed, distance) = Ramp(state.Speed, 0, slowing, duration);
            var stopping = Advance(state, command, tuning, duration, gear, feedback, remainingSpeed,
                distance * Math.Cos(degrees * Math.PI / 180), distance, changingDirection: true);
            if (!driveThrough) return stopping;

            // Consume the shift only once; propulsion starts at rest for the remainder of the tick.
            var restart = Step(stopping.State, command with { Shift = 0 }, tuning, delta - duration, ground);
            return restart with { ShiftFeedback = feedback, GroundTravel = distance + restart.GroundTravel };
        }
        if (state.ChangingDirection && gear != 0 && state.Speed == 0 &&
            (command.Accelerator == 0 || command.Brake > 0))
            return Advance(state, command, tuning, delta, gear, feedback, 0, 0, 0, changingDirection: true);

        if (ground is { Degrees: not 0 } grade)
        {
            (double gradeSpeed, double gradeTravel) = DriveGrade(state.Speed, gear, command, tuning, delta, grade);
            double horizontalTravel = gradeTravel * Math.Cos(grade.Degrees * Math.PI / 180);
            return Advance(state, command, tuning, delta, gear, feedback, gradeSpeed, horizontalTravel, gradeTravel);
        }

        double speed = state.Speed;
        double magnitude = Math.Abs(speed);
        double limit = tuning.SpeedLimit(gear);
        bool overspeed = gear != 0 && magnitude > limit;
        double target;
        double rate;
        bool driving = false;
        if (overspeed)
        {
            target = command.Brake > 0 ? 0 : Math.CopySign(limit, speed);
            rate = tuning.DownshiftSlowing;
        }
        else if (command.Brake > 0)
        {
            target = 0;
            rate = command.Brake * tuning.Braking;
        }
        else if (gear != 0 && command.Accelerator > 0)
        {
            target = Math.Sign(gear) * limit;
            rate = 0;
            driving = true;
        }
        else
        {
            target = 0;
            rate = tuning.Resistance;
        }

        // Split brake recovery at the gear limit so a partial brake resumes its own rate below it.
        double travel;
        double nextSpeed;
        if (driving)
            (nextSpeed, travel) = Drive(speed, gear, command.Accelerator, tuning, delta);
        else if (overspeed && command.Brake > 0 && (magnitude - limit) / rate < delta)
        {
            double recoveryTime = (magnitude - limit) / rate;
            double boundarySpeed = Math.CopySign(limit, speed);
            travel = (speed + boundarySpeed) * 0.5 * recoveryTime;
            (nextSpeed, double remainderTravel) = Ramp(boundarySpeed, 0, command.Brake * tuning.Braking, delta - recoveryTime);
            travel += remainderTravel;
        }
        else
            (nextSpeed, travel) = Ramp(speed, target, rate, delta);
        if (!driving && Math.Abs(nextSpeed) <= tuning.StoppedThreshold)
            nextSpeed = 0;

        return Advance(state, command, tuning, delta, gear, feedback, nextSpeed, travel, travel);
    }

    private static MovementStep Advance(MovementState state, DrivingCommand command, MovementTuning tuning,
        double delta, int gear, string? feedback, double nextSpeed, double travel, double groundTravel,
        bool changingDirection = false)
    {
        double magnitude = Math.Abs(state.Speed);
        double turnLimit = tuning.RestTurnRate + (tuning.FastTurnRate - tuning.RestTurnRate) *
            Math.Clamp((magnitude + Math.Abs(nextSpeed)) * 0.5 / tuning.SpeedLimit(5), 0, 1);
        (double turnRate, double headingChange) = Ramp(state.TurnRate,
            command.Steering * turnLimit, tuning.TurnResponse, delta);
        double midpointHeading = (state.Heading + headingChange * 0.5) * Math.PI / 180;
        double heading = Math.IEEERemainder(state.Heading + headingChange, 360);
        return new MovementStep(new MovementState(
            state.X + Math.Sin(midpointHeading) * travel,
            state.Z - Math.Cos(midpointHeading) * travel,
            nextSpeed, heading, turnRate, gear, changingDirection), feedback, groundTravel);
    }

    private static double SteepSlowing(double uphillDegrees) => 1.5 * Math.Clamp((uphillDegrees - 30) / 15, 0, 1);

    private static (double Value, double Integral) DriveGrade(double speed, int gear, DrivingCommand command,
        MovementTuning tuning, double delta, GroundGrade grade)
    {
        double gravity = -grade.Gravity * Math.Sin(grade.Degrees * Math.PI / 180);
        double limit = tuning.SpeedLimit(gear);
        double friction = command.Brake > 0 ? command.Brake * tuning.Braking : tuning.Resistance;
        double steepUphillSlowing = SteepSlowing(Math.Abs(grade.Degrees));
        double uphillLoad = Math.Max(0, -Math.Sign(gear) * gravity);
        double Propulsion(double value) => command.Brake == 0 && gear != 0 && command.Accelerator > 0
            ? Math.Sign(gear) * command.Accelerator * DrivePull(tuning, gear, Math.Abs(value) / limit, uphillLoad)
            : 0;
        double Acceleration(double value)
        {
            if (value == 0)
            {
                double force = gravity + Propulsion(0);
                double acceleration = Math.CopySign(Math.Max(0, Math.Abs(force) - friction), force);
                return gear != 0 && acceleration * Math.Sign(gear) < 0 ? 0 : acceleration;
            }
            int direction = Math.Sign(value);
            double uphillSlowing = value * grade.Degrees > 0 ? steepUphillSlowing : 0;
            double below = gravity + Propulsion(value) - direction * (friction + uphillSlowing);
            double above = gravity - direction * (Math.Max(tuning.DownshiftSlowing, command.Brake * tuning.Braking) + uphillSlowing);
            if (gear == 0 || Math.Abs(value) < limit - 1e-10) return below;
            if (Math.Abs(value) > limit + 1e-10) return above;
            // At the cap, hold only when both sides point toward it; gravity may carry us through.
            if (below * direction >= 0 && above * direction <= 0) return 0;
            return above * direction > 0 ? above : below;
        }

        double travel = 0;
        int steps = checked((int)Math.Ceiling(delta * 240));
        double step = delta / steps;
        for (int i = 0; i < steps; i++)
        {
            double remaining = step;
            while (remaining > 1e-10)
            {
                double acceleration = Acceleration(speed);
                double predicted = speed + acceleration * remaining;
                bool crossesZero = speed != 0 && predicted * speed <= 0;
                bool crossesLimit = gear != 0 && acceleration != 0 && speed * acceleration >= 0 &&
                    Math.Abs(speed) < limit && Math.Abs(predicted) >= limit;
                bool recoversLimit = gear != 0 && Math.Abs(speed) > limit &&
                    Math.Abs(predicted) <= limit && predicted * speed > 0;
                if (crossesZero || crossesLimit || recoversLimit)
                {
                    double boundary = crossesZero ? 0 : Math.CopySign(limit, speed == 0 ? acceleration : speed);
                    double duration = (boundary - speed) / acceleration;
                    travel += (speed + boundary) * 0.5 * duration;
                    speed = boundary;
                    remaining -= duration;
                    continue;
                }
                double midpoint = speed + acceleration * remaining * 0.5;
                double next = speed + Acceleration(midpoint) * remaining;
                // The midpoint torque may move an event slightly earlier than its initial prediction.
                if (speed != 0 && next * speed < 0) next = 0;
                travel += (speed + next) * 0.5 * remaining;
                speed = next;
                remaining = 0;
            }
        }
        return (speed, travel);
    }

    private static (double Value, double Integral) Ramp(double value, double target, double rate, double delta)
    {
        if (rate == 0 || value == target)
            return (value, value * delta);
        double duration = Math.Min(delta, Math.Abs(target - value) / rate);
        double next = value + Math.Sign(target - value) * rate * duration;
        return (next, (value + next) * 0.5 * duration + next * (delta - duration));
    }

    private static double DrivePull(MovementTuning tuning, int gear, double ratio, double uphillLoad)
    {
        double nominal = tuning.Acceleration * TorqueMultiplier(gear, ratio) * tuning.PullRatio;
        if (uphillLoad <= 0 || gear > 2) return nominal;

        // Low gears draw on a finite pulling reserve under load, not on the flat.
        // The falling ceiling sets a sustainable crawl speed rather than a hill speed clamp.
        double capacity = gear == 2 ? 4.0 - 0.8 * ratio : 5.7 - 1.55 * ratio;
        double reserve = Math.Max(0, capacity * tuning.PullRatio - nominal);
        return nominal + Math.Min(0.9 * uphillLoad, reserve);
    }

    private static double TorqueMultiplier(int gear, double ratio)
    {
        ReadOnlySpan<(double Ratio, double Multiplier)> curve = TorqueCurves[gear + 1];
        ratio = Math.Clamp(ratio, 0, 1);
        for (int i = 1; i < curve.Length; i++)
        {
            if (ratio <= curve[i].Ratio)
            {
                var lower = curve[i - 1];
                var upper = curve[i];
                return lower.Multiplier + (upper.Multiplier - lower.Multiplier) *
                    (ratio - lower.Ratio) / (upper.Ratio - lower.Ratio);
            }
        }
        return curve[^1].Multiplier;
    }

    private static (double Value, double Integral) Drive(double speed, int gear, double accelerator,
        MovementTuning tuning, double delta)
    {
        int direction = Math.Sign(gear);
        double travel = 0;

        double limit = tuning.SpeedLimit(gear);
        double magnitude = Math.Abs(speed);
        double NetAcceleration(double value) => accelerator * DrivePull(tuning, gear, value / limit, 0) - tuning.Resistance;

        // Bounded midpoint steps resolve torque changes without depending on the physics tick size.
        int steps = checked((int)Math.Ceiling(delta * 120));
        double step = delta / steps;
        for (int i = 0; i < steps; i++)
        {
            double midpoint = Math.Clamp(magnitude + NetAcceleration(magnitude) * step * 0.5, 0, limit);
            double next = Math.Clamp(magnitude + NetAcceleration(midpoint) * step, 0, limit);
            travel += direction * (magnitude + next) * 0.5 * step;
            magnitude = next;
        }
        return (direction * magnitude, travel);
    }
}
