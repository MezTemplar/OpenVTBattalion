using System;

namespace OpenVTBattalion.Simulation;

public readonly record struct DrivingCommand(double Accelerator, double Brake, double Steering, int Shift = 0);

public readonly record struct MovementState(
    double X = 0, double Z = 0, double Speed = 0, double Heading = 0,
    double TurnRate = 0, int Gear = 0);

public sealed record MovementTuning
{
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

    public double SpeedLimit(int gear) => gear switch
    {
        -1 => ReverseLimit, 0 => 0, 1 => FirstLimit, 2 => SecondLimit,
        3 => ThirdLimit, 4 => FourthLimit, 5 => FifthLimit,
        _ => throw new ArgumentOutOfRangeException(nameof(gear))
    };

    public void Validate()
    {
        foreach (double value in new[] { Acceleration, Braking, Resistance, DownshiftSlowing,
            RestTurnRate, FastTurnRate, TurnResponse, StoppedThreshold, ReverseLimit,
            FirstLimit, SecondLimit, ThirdLimit, FourthLimit, FifthLimit })
            if (!double.IsFinite(value) || value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Movement tuning must be finite and positive.");
        if (FirstLimit > SecondLimit || SecondLimit > ThirdLimit || ThirdLimit > FourthLimit || FourthLimit > FifthLimit)
            throw new ArgumentException("Forward gear limits must be nondecreasing.");
    }
}

public readonly record struct MovementStep(MovementState State, string? ShiftFeedback);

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

    public static MovementStep Step(MovementState state, DrivingCommand command, MovementTuning tuning, double delta)
    {
        if (!double.IsFinite(delta) || delta <= 0)
            throw new ArgumentOutOfRangeException(nameof(delta));
        if (!double.IsFinite(command.Accelerator) || command.Accelerator is < 0 or > 1 ||
            !double.IsFinite(command.Brake) || command.Brake is < 0 or > 1 ||
            !double.IsFinite(command.Steering) || command.Steering is < -1 or > 1 || command.Shift is < -1 or > 1)
            throw new ArgumentOutOfRangeException(nameof(command));
        if (!double.IsFinite(state.X) || !double.IsFinite(state.Z) || !double.IsFinite(state.Speed) ||
            !double.IsFinite(state.Heading) || !double.IsFinite(state.TurnRate))
            throw new ArgumentOutOfRangeException(nameof(state));
        _ = tuning.SpeedLimit(state.Gear);

        int gear = state.Gear;
        string? feedback = null;
        if (command.Shift != 0)
        {
            int requested = gear + command.Shift;
            if (requested is < -1 or > 5)
                feedback = "Gear range endpoint";
            else if (requested != 0 && Math.Abs(state.Speed) > tuning.StoppedThreshold &&
                Math.Sign(requested) != Math.Sign(state.Speed))
                feedback = "Stop before changing drive direction";
            else
                gear = requested;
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

        double turnLimit = tuning.RestTurnRate + (tuning.FastTurnRate - tuning.RestTurnRate) *
            Math.Clamp((magnitude + Math.Abs(nextSpeed)) * 0.5 / tuning.FifthLimit, 0, 1);
        (double turnRate, double headingChange) = Ramp(state.TurnRate,
            command.Steering * turnLimit, tuning.TurnResponse, delta);
        double midpointHeading = (state.Heading + headingChange * 0.5) * Math.PI / 180;
        double heading = Math.IEEERemainder(state.Heading + headingChange, 360);
        return new MovementStep(new MovementState(
            state.X + Math.Sin(midpointHeading) * travel,
            state.Z - Math.Cos(midpointHeading) * travel,
            nextSpeed, heading, turnRate, gear), feedback);
    }

    private static (double Value, double Integral) Ramp(double value, double target, double rate, double delta)
    {
        if (rate == 0 || value == target)
            return (value, value * delta);
        double duration = Math.Min(delta, Math.Abs(target - value) / rate);
        double next = value + Math.Sign(target - value) * rate * duration;
        return (next, (value + next) * 0.5 * duration + next * (delta - duration));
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
        // Direction engagement can be accepted with a small opposing residual speed.
        if (speed * direction < 0)
        {
            double stoppingTime = Math.Abs(speed) / tuning.Resistance;
            (speed, travel) = Ramp(speed, 0, tuning.Resistance, delta);
            if (stoppingTime >= delta)
                return (speed, travel);
            delta -= stoppingTime;
        }

        double limit = tuning.SpeedLimit(gear);
        double magnitude = Math.Abs(speed);
        double NetAcceleration(double value) => accelerator * tuning.Acceleration *
            TorqueMultiplier(gear, value / limit) - tuning.Resistance;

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
