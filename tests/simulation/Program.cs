using OpenVTBattalion.Controls;
using OpenVTBattalion.Simulation;

var tuning = new MovementTuning();
tuning.Validate();
int passed = 0;
void Check(string name, Action test)
{
    test();
    Console.WriteLine($"PASS {name}");
    passed++;
}
void Near(double actual, double expected, double tolerance = 1e-6)
{
    if (!double.IsFinite(actual) || Math.Abs(actual - expected) > tolerance)
        throw new InvalidOperationException($"Expected {expected} +/- {tolerance}, got {actual}");
}
void Require(bool value, string message)
{
    if (!value) throw new InvalidOperationException(message);
}
MovementState Run(MovementState state, DrivingCommand command, int ticks, double step = 1.0 / 60,
    MovementTuning? settings = null)
{
    for (int i = 0; i < ticks; i++) state = MovementModel.Step(state, command, settings ?? tuning, step).State;
    return state;
}

Check("Strong first/Reverse and sluggish second launch for both presets", () =>
{
    foreach (double nominal in new[] { 1.0, 1.5 })
    {
        var settings = tuning with { Acceleration = nominal };
        foreach (var sample in new[] { (Gear: 1, Multiplier: 0.90), (Gear: 2, Multiplier: 0.35), (Gear: -1, Multiplier: 0.90) })
        {
            var initial = MovementModel.Step(new(Gear: sample.Gear), new(1, 0, 0), settings, 1e-6).State;
            Near(Math.Abs(initial.Speed) / 1e-6, nominal * sample.Multiplier - settings.Resistance, 1e-5);
            Require(Math.Sign(initial.Speed) == Math.Sign(sample.Gear), "Wrong launch direction");
            var moving = Run(new(Gear: sample.Gear), new(1, 0, 0), 60, settings: settings);
            Require(Math.Abs(moving.Speed) > settings.StoppedThreshold, "Slow launch was suppressed");
        }
        Require(Run(new(Gear: 1), new(1, 0, 0), 60, settings: settings).Speed >
            Run(new(Gear: 2), new(1, 0, 0), 60, settings: settings).Speed * 3, "Second gear is not sluggish");
    }
});
Check("High-gear rest, residual motion, and zero-band boundaries", () =>
{
    foreach (double nominal in new[] { 1.0, 1.5 })
    foreach (var band in new[] { (Gear: 3, Kmh: 7.0), (Gear: 4, Kmh: 7.5), (Gear: 5, Kmh: 18.0) })
    {
        var settings = tuning with { Acceleration = nominal };
        var stationary = Run(new(Gear: band.Gear), new(1, 0, 1), 600, settings: settings);
        Near(stationary.Speed, 0); Near(stationary.X, 0); Near(stationary.Z, 0);
        Require(Math.Abs(stationary.Heading) > 1, "High-gear stationary steering failed");
        foreach (double speed in new[] { 1e-6, band.Kmh / 3.6 })
        {
            var result = MovementModel.Step(new(Speed: speed, Gear: band.Gear), new(1, 0, 0), settings, 0.01).State;
            Near(result.Speed, Math.Max(0, speed - settings.Resistance * 0.01));
            Near(Run(new(Speed: speed, Gear: band.Gear), new(1, 0, 0), 2400, settings: settings).Speed, 0);
        }
    }
});
Check("Torque interpolation and continuity determine acceleration", () =>
{
    foreach (double nominal in new[] { 1.0, 1.5 })
    {
        var settings = tuning with { Acceleration = nominal };
        foreach (var sample in new[] { (Gear: 2, Ratio: 0.325, Multiplier: 0.55),
            (Gear: 3, Ratio: 0.485, Multiplier: 0.73), (Gear: 4, Ratio: 0.50, Multiplier: 0.585),
            (Gear: 5, Ratio: 0.45, Multiplier: 1.575), (Gear: -1, Ratio: 0.25, Multiplier: 0.825) })
        {
            double speed = tuning.SpeedLimit(sample.Gear) * sample.Ratio * Math.Sign(sample.Gear);
            var next = MovementModel.Step(new(Speed: speed, Gear: sample.Gear), new(1, 0, 0), settings, 1e-6).State;
            Near((Math.Abs(next.Speed) - Math.Abs(speed)) / 1e-6, nominal * sample.Multiplier - settings.Resistance, 1e-5);
        }
        foreach (var knot in new[] { (Gear: -1, Ratio: 0.50), (Gear: 1, Ratio: 0.50),
            (Gear: 2, Ratio: 0.15), (Gear: 2, Ratio: 0.50), (Gear: 3, Ratio: 0.20),
            (Gear: 3, Ratio: 0.40), (Gear: 3, Ratio: 0.57), (Gear: 4, Ratio: 0.15),
            (Gear: 4, Ratio: 0.40), (Gear: 4, Ratio: 0.70), (Gear: 5, Ratio: 0.18),
            (Gear: 5, Ratio: 0.40), (Gear: 5, Ratio: 0.50) })
        {
            double Acceleration(double r)
            {
                double speed = settings.SpeedLimit(knot.Gear) * r * Math.Sign(knot.Gear);
                var next = MovementModel.Step(new(Speed: speed, Gear: knot.Gear), new(1, 0, 0), settings, 1e-6).State;
                return (Math.Abs(next.Speed) - Math.Abs(speed)) / 1e-6;
            }
            Near(Acceleration(knot.Ratio - 1e-6), Acceleration(knot.Ratio + 1e-6), 1e-4);
        }
    }
});
Check("Useful shifts, premature-shift slowing, and downshift torque recovery", () =>
{
    foreach (double nominal in new[] { 1.0, 1.5 })
    {
        var settings = tuning with { Acceleration = nominal };
        for (int gear = 1; gear < 5; gear++)
        {
            double speed = settings.SpeedLimit(gear);
            var shifted = MovementModel.Step(new(Speed: speed, Gear: gear), new(1, 0, 0, 1), settings, 0.01);
            Require(shifted.State.Gear == gear + 1 && shifted.ShiftFeedback == null, "Useful shift rejected");
            Require(shifted.State.Speed > speed && shifted.State.Speed - speed <= 2 * nominal * 0.01,
                "Useful shift did not accelerate within torque bounds");
        }
        double initial = 5 / 3.6;
        var bogged = MovementModel.Step(new(Speed: initial, Gear: 2), new(1, 0, 0, 1), settings, 0.01).State;
        Near(bogged.Speed, initial - settings.Resistance * 0.01);
        var recovered = MovementModel.Step(bogged, new(1, 0, 0, -1), settings, 0.01).State;
        Require(recovered.Gear == 2 && recovered.Speed > bogged.Speed, "Downshift did not restore propulsion");
    }
});
Check("All gear caps and partial-pedal zero/negative balances remain finite", () =>
{
    foreach (double nominal in new[] { 1.0, 1.5 })
    {
        var settings = tuning with { Acceleration = nominal };
        foreach (int gear in new[] { -1, 1, 2, 3, 4, 5 })
        {
            double limit = settings.SpeedLimit(gear);
            var state = new MovementState(Speed: Math.Sign(gear) * limit * 0.65, Gear: gear);
            for (int i = 0; i < 7200; i++)
            {
                var next = MovementModel.Step(state, new(1, 0, 0), settings, 1.0 / 60).State;
                Require(double.IsFinite(next.Speed) && Math.Abs(next.Speed) <= limit + 1e-9, "Gear cap exceeded");
                Require(Math.Abs(next.Speed - state.Speed) <= 2 * nominal / 60 + 1e-9, "Torque bound exceeded");
                state = next;
            }
            Near(Math.Abs(state.Speed), limit);
        }
        double equilibrium = settings.SecondLimit * 0.5;
        double pedal = settings.Resistance / (nominal * 0.70);
        var held = Run(new(Speed: equilibrium, Gear: 2), new(pedal, 0, 0), 600, settings: settings);
        Near(held.Speed, equilibrium); Near(held.Z, -equilibrium * 10);
        var slowing = MovementModel.Step(new(Speed: equilibrium, Gear: 2), new(pedal * 0.5, 0, 0), settings, 0.1).State;
        Require(slowing.Speed < equilibrium && slowing.Speed > 0, "Weak propulsion did not slow");
        Near(Run(new(Gear: 1), new(0.01, 0, 0), 600, settings: settings).Speed, 0);
        Near(Run(new(Speed: 0.01, Gear: -1), new(0.01, 0, 0), 600, settings: settings).Speed, 0);
        var nearDirectionChange = MovementModel.Step(new(Speed: -0.01, Gear: 0), new(1, 0, 0, 1), settings, 1e-6).State;
        Require(nearDirectionChange.Gear == 1 && nearDirectionChange.Speed < 0, "Shift snapped residual velocity");
    }
});
Check("Preset B shift-at-limit times and slightly early fifth gear", () =>
{
    var settings = tuning with { Acceleration = 1.5 };
    double TimeTo(MovementState state, double target)
    {
        for (int i = 0; i < 120 * 30; i++)
        {
            if (Math.Abs(state.Speed) >= target - 1e-6) return i / 120.0;
            state = MovementModel.Step(state, new(1, 0, 0), settings, 1.0 / 120).State;
        }
        throw new InvalidOperationException($"Did not reach {target * 3.6:F1} km/h");
    }
    double first = TimeTo(new(Gear: 1), settings.FirstLimit);
    double second = TimeTo(new(Speed: settings.FirstLimit, Gear: 2), settings.SecondLimit);
    double third = TimeTo(new(Speed: settings.SecondLimit, Gear: 3), settings.ThirdLimit);
    double fourth = TimeTo(new(Speed: settings.ThirdLimit, Gear: 4), settings.FourthLimit);
    double fifth = TimeTo(new(Speed: settings.FourthLimit, Gear: 5), settings.FifthLimit);
    Near(first, 3.5, 0.2); Near(second, 3.5, 0.2); Near(third, 3.5, 0.2); Near(fourth, 4.5, 0.2);
    Require(fifth is >= 4.8 and <= 5.2, $"Gear 5 pull was {fifth:F3} s");
    double early = 40 / 3.6;
    var pulling = MovementModel.Step(new(Speed: early, Gear: 5), new(1, 0, 0), settings, 1e-4).State;
    Require((pulling.Speed - early) / 1e-4 > 1.0, "Slightly early fifth gear stalled");
    Console.WriteLine($"  preset B shift-at-limit: {first:F3}, {second:F3}, {third:F3}, {fourth:F3}, {fifth:F3} s");
});
Check("Brake priority, proportional braking, no reversal in either direction", () =>
{
    foreach (int direction in new[] { -1, 1 })
    {
        var state = new MovementState(Speed: direction * 2, Gear: direction);
        Near(MovementModel.Step(state, new(1, 0.5, 0), tuning, 0.1).State.Speed, direction * 1.7);
        Near(Run(state, new(1, 1, 0), 120).Speed, 0);
    }
});
Check("Coasting and Neutral remove drive but preserve braking", () =>
{
    Near(Run(new(Speed: 2, Gear: 0), new(1, 0, 0), 60).Speed, 1.75);
    Near(Run(new(Speed: -2, Gear: 0), new(0, 0, 0), 60).Speed, -1.75);
    Near(Run(new(Speed: 2, Gear: 0), new(1, 1, 0), 60).Speed, 0);
    Near(Run(new(Speed: 0.1, Gear: 0), default, 120).Speed, 0);
});
Check("Stationary turning, response bounds, and turning release", () =>
{
    var state = Run(new(), new(0, 0, 1), 60);
    Near(state.X, 0); Near(state.Z, 0); Near(state.TurnRate, 15); Near(state.Heading, 11.25);
    state = Run(state, default, 60);
    Near(state.TurnRate, 0); Near(state.Heading, 15);
    foreach (int sign in new[] { -1, 1 })
    {
        var fast = MovementModel.Step(new(Speed: sign * tuning.FifthLimit, TurnRate: 5, Gear: sign < 0 ? 0 : 5),
            new(0, 0, 1), tuning, 0.01).State;
        Require(fast.TurnRate >= 5 && fast.TurnRate < 5.01, "Turn rate does not use speed magnitude");
    }
});
Check("Opposing shifts engage immediately, stop smoothly and cancel in Neutral", () =>
{
    foreach (int direction in new[] { -1, 1 })
    {
        var neutral = MovementModel.Step(new(Speed: 12 * direction, Gear: direction),
            new(0, 0, 0, -direction), tuning, 0.1).State;
        Near(neutral.Speed * direction, 11.975);
        var selected = MovementModel.Step(neutral, new(0, 0, 0, -direction), tuning, 0.25);
        Require(selected.ShiftFeedback == null && selected.State.Gear == -direction, "Opposing gear not engaged");
        Near(selected.State.Speed * direction, 10.475);
        var cancelled = MovementModel.Step(selected.State, new(1, 0, 0, direction), tuning, 0.1).State;
        Require(cancelled.Gear == 0 && !cancelled.ChangingDirection, "Neutral did not cancel reversal");
        Near(cancelled.Speed * direction, 10.45);
        var stopped = Run(selected.State, default, 180);
        Near(stopped.Speed, 0);
        Near((neutral.Z - stopped.Z) * direction, 11.975 * 11.975 / 12);
        Require(Run(stopped, new(1, 0, 0), 30).Speed * direction < 0, "Throttle did not start selected drive");
    }
});
Check("Opposing shifts split at zero with held throttle, braking and slope hold", () =>
{
    foreach (int direction in new[] { -1, 1 })
    foreach (double slope in new[] { -45.0, 0, 20 })
    {
        var grade = new GroundGrade(direction * slope);
        var initial = new MovementState(Speed: 3 * direction);
        var shift = new DrivingCommand(1, 0, 0, -direction);
        var first = MovementModel.Step(initial, shift, tuning, 0.1, grade);
        Require(first.State.Speed * direction is > 0 and <= 2.4, "Automatic slowing below 6 m/s² or instant reversal");
        var stopped = MovementModel.Step(initial, shift with { Accelerator = 0 }, tuning, 1, grade);
        Near(stopped.State.Speed, 0);
        Near(MovementModel.Step(stopped.State, default, tuning, 1, grade).State.Speed, 0);
        Near(MovementModel.Step(initial, shift with { Brake = 1 }, tuning, 1, grade).State.Speed, 0);
        var release = MovementModel.Step(stopped.State, new(0, 0, 0, direction), tuning, 0.1, grade);
        Require(release.State.Gear == 0 && !release.State.ChangingDirection, "Neutral did not release hold");
        if (slope != 0) Require(release.State.Speed * grade.Degrees < 0, "Neutral did not restore gravity");
        if (slope == -45) continue; // Insufficient uphill launch torque, not a shift rejection.
        var combined = MovementModel.Step(initial, shift, tuning, 0.75, grade);
        Require(combined.State.Gear == -direction && combined.State.Speed * direction < 0, "Held throttle did not reverse");
        foreach (int hz in new[] { 30, 60, 120 })
        {
            var state = initial;
            for (int i = 0; i < hz; i++)
                state = MovementModel.Step(state, shift with { Shift = i == 0 ? -direction : 0 }, tuning, 1.0 / hz, grade).State;
            var oneSecond = MovementModel.Step(initial, shift, tuning, 1, grade);
            Near(state.Speed, oneSecond.State.Speed, 0.0001);
            Near(state.Z, oneSecond.State.Z, 0.0001);
        }
    }
});
Check("Shift endpoints and held-button edges", () =>
{
    var input = new DrivingInput();
    Near(input.Read(0, 0, 0, false, true).Shift, 1);
    Near(input.Read(0, 0, 0, false, true).Shift, 0);
    input.Read(0, 0, 0, false, false);
    Near(input.Read(0, 0, 0, true, false).Shift, -1);
    foreach (var pair in new[] { (Gear: -1, Shift: -1), (Gear: 5, Shift: 1) })
    {
        var result = MovementModel.Step(new(Gear: pair.Gear), new(0, 0, 0, pair.Shift), tuning, 0.01);
        Require(result.State.Gear == pair.Gear && result.ShiftFeedback != null, "Endpoint wrapped or lacked feedback");
    }
});
Check("Downshift recovery is bounded, does not snap, stack, or overshoot", () =>
{
    var initial = new MovementState(Speed: tuning.FifthLimit, Gear: 5);
    var first = MovementModel.Step(initial, new(1, 0, 0, -1), tuning, 1.0 / 60).State;
    Near(first.Speed, initial.Speed - 3.0 / 60);
    Near(MovementModel.Step(initial, new(1, 1, 0, -1), tuning, 1.0 / 60).State.Speed, first.Speed);
    var atLimit = Run(first, new(1, 0, 0), 600);
    Near(atLimit.Speed, tuning.FourthLimit);
    double boundary = tuning.FourthLimit;
    var crossing = MovementModel.Step(new(Speed: boundary + 0.15, Gear: 4), new(1, 0.5, 0), tuning, 0.1).State;
    Near(crossing.Speed, boundary - 0.15);
});
var cockpitProfile = new CockpitProfile(new(6, 0.1, 0.9), new(6, 0.1, -0.8), new(3, -1, 1), new(4, 1, -1));
double[] RestAxes() => new double[] { 0, 0, 0, -1, 1, 0, 0.1, 0, 0, 0 };
Check("Cockpit setup detects measured axes, rejects ambiguous endpoints and normalizes independent pedals", () =>
{
    var axes = RestAxes();
    var setup = new CockpitSetup();
    setup.Capture(axes);
    Require(setup.Capture(axes) != "", "Accepted rest as steering");
    axes[6] = 0.9;
    axes[3] = 1;
    Require(setup.Capture(axes) != "", "Accepted simultaneous controls");
    axes[3] = -1;
    setup.Capture(axes);
    Require(setup.Capture(axes) != "", "Accepted same endpoint twice");
    axes[6] = -0.8;
    setup.Capture(axes);
    axes = RestAxes(); axes[3] = 1;
    setup.Capture(axes);
    Require(setup.Capture(axes) != "", "Accepted combined pedal axis");
    axes = RestAxes(); axes[4] = -1;
    setup.Capture(axes);
    Require(setup.Profile == cockpitProfile && cockpitProfile.Valid, "Incorrect calibration");
    var input = new CockpitInput();
    input.Read(cockpitProfile, RestAxes(), 2, 0.05);
    axes[3] = 0.05; axes[6] = 1;
    var both = input.Read(cockpitProfile, axes, 4, 0.05);
    Near(both.Steering, -1); Near(both.Accelerator, 1); Near(both.Brake, 0.5);
    Near(MovementModel.Step(new(Gear: 1), both, tuning, 0.1).State.Speed, 0);
    axes[6] = -0.8;
    Near(input.Read(cockpitProfile, axes, 4, 0.05).Steering, 1);
});
Check("Cockpit calibration survives serialization and invalid profiles disarm", () =>
{
    var json = System.Text.Json.JsonSerializer.Serialize(cockpitProfile);
    var saved = System.Text.Json.JsonSerializer.Deserialize<CockpitProfile>(json);
    Require(saved == cockpitProfile, "Saved calibration changed");
    var input = new CockpitInput();
    var axes = RestAxes();
    input.Read(cockpitProfile, axes, 4, 0.05);
    axes[4] = -1;
    Require(input.Read(cockpitProfile, axes, 12, 0.05) is { Accelerator: 0, SelectedGear: null }, "Ambiguous gear drove");
    var invalid = cockpitProfile with { Brake = cockpitProfile.Accelerator };
    Require(input.Read(invalid, axes, 4, 0.05) == default && !input.Armed, "Invalid profile remained armed");
    foreach (var command in new[] { new DrivingCommand(0, 0, 0, 1, 3), new DrivingCommand(0, 0, 0, SelectedGear: 6) })
    {
        try { MovementModel.Step(default, command, tuning, 0.01); }
        catch (ArgumentOutOfRangeException) { continue; }
        throw new InvalidOperationException("Invalid gear command accepted");
    }
});
Check("Cockpit lever is absolute, unknown is not Neutral and rearming requires released controls", () =>
{
    var input = new CockpitInput();
    var axes = RestAxes();
    DrivingCommand Read(int mask) => input.Read(cockpitProfile, axes, mask, 0.05);
    Require(Read(0) == default && Read(6) == default, "Unknown or ambiguous selector armed the cockpit");
    axes[4] = -1;
    Require(Read(64) == default, "Held throttle engaged on selection");
    axes[4] = 0.99;
    var state = new MovementState(Speed: 12);
    foreach (int gear in new[] { 5, 5, 2, 4, 3, 1, -1, 0 })
    {
        var command = Read(1 << (gear + 1));
        state = MovementModel.Step(state, command, tuning, 0.01).State;
        Require(command.SelectedGear == gear && state.Gear == gear, "Wrong maintained gear");
        if (gear == -1) Require(state.ChangingDirection && state.Speed > 0, "Direct reversal bypassed smooth stop");
        Require(MovementModel.Step(state, Read(0), tuning, 0.01).State.Gear == gear, "Release shifted to Neutral");
    }
    input.Clear();
    axes[3] = 1;
    Require(Read(1) == default, "Held brake rearmed on reconnect");
    axes[3] = -1; axes[6] = 0.9;
    Require(Read(1) == default, "Deflected steering rearmed on reconnect");
    axes[6] = 0.1;
    Require(Read(1).SelectedGear == -1, "Did not accept held Reverse after releasing controls");
});
Check("Input loss clears commands and requires neutral before rearming", () =>
{
    var input = new DrivingInput();
    input.Read(1, 0, 1, false, true);
    Require(input.Read(1, 0, 1, false, true, false) == default, "Lost source retained commands");
    Require(input.Read(1, 0, 1, false, true) == default, "Held controls reactivated on reconnect");
    input.Read(0, 0, 0, false, false);
    Near(input.Read(1, 0, 0, false, true).Shift, 1);
});
Check("Keyboard/gamepad/cockpit-controller logical parity", () =>
{
    var keyboard = new DrivingInput(); var gamepad = new DrivingInput(); var cockpitController = new CockpitInput();
    var axes = RestAxes();
    cockpitController.Read(cockpitProfile, axes, 2, 0.05);
    MovementState a = new(), b = new(), c = new();
    for (int i = 0; i < 600; i++)
    {
        double accelerator = i < 300 ? 1 : 0, brake = i >= 300 ? 1 : 0;
        axes[4] = 1 - accelerator * 2;
        axes[3] = brake * 2 - 1;
        a = MovementModel.Step(a, keyboard.Read(accelerator, brake, 0, false, i == 0), tuning, 1.0 / 60).State;
        b = MovementModel.Step(b, gamepad.Read(accelerator, brake, 0, false, i == 0), tuning, 1.0 / 60).State;
        c = MovementModel.Step(c, cockpitController.Read(cockpitProfile, axes, 4, 0.05), tuning, 1.0 / 60).State;
        Near(a.X, b.X); Near(a.Z, b.Z); Near(a.Speed, b.Speed); Near(a.Heading, b.Heading);
        Near(a.TurnRate, b.TurnRate); Near(a.Gear, b.Gear);
        Near(a.X, c.X); Near(a.Z, c.Z); Near(a.Speed, c.Speed); Near(a.Heading, c.Heading); Near(a.Gear, c.Gear);
    }
});
Check("30/60/120 Hz ten-second trajectories meet approved tolerances", () =>
{
    MovementState[] Trajectory(int hz, MovementTuning settings, bool earlyShift)
    {
        MovementState state = earlyShift ? new(Speed: 5 / 3.6, Gear: 2) : new(Gear: 1);
        var samples = new MovementState[11];
        samples[0] = state;
        for (int i = 0; i < hz * 10; i++)
        {
            double t = (double)i / hz;
            int shift = earlyShift ? (i == 0 ? 1 : i == hz * 2 || i == hz * 3 ? -1 : 0) :
                (i == hz * 4 || i == hz * 8 ? 1 : 0);
            var command = new DrivingCommand(t < 9 ? 1 : 0, t >= 9 ? 1 : 0, t >= 2 && t < 5 ? 0.6 : 0, shift);
            state = MovementModel.Step(state, command, settings, 1.0 / hz).State;
            if ((i + 1) % hz == 0) samples[(i + 1) / hz] = state;
        }
        if (earlyShift)
        {
            Require(samples[2].Speed < samples[0].Speed, "Early-shift trajectory did not bog");
            Require(samples[4].Speed > samples[2].Speed && samples[7].Speed > samples[4].Speed && samples[7].Gear == 1,
                "Early-shift trajectory did not recover");
        }
        else
        {
            Require(samples[5].Gear == 2 && samples[9].Gear == 3, "Moving shifts were not exercised");
            Require(samples[7].Speed > settings.FirstLimit && samples[9].Speed > samples[8].Speed,
                "Trajectory did not exercise useful acceleration");
        }
        return samples;
    }
    foreach (double nominal in new[] { 1.0, 1.5 })
    foreach (bool earlyShift in new[] { false, true })
    {
        var settings = tuning with { Acceleration = nominal };
        var reference = Trajectory(120, settings, earlyShift);
        foreach (int hz in new[] { 30, 60 })
        {
            var samples = Trajectory(hz, settings, earlyShift);
            double maximumDistance = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                var state = samples[i]; var expected = reference[i];
                double distance = Math.Sqrt(Math.Pow(state.X - expected.X, 2) + Math.Pow(state.Z - expected.Z, 2));
                Near(state.Speed, expected.Speed, 0.1); Near(distance, 0, 1);
                Near(Math.IEEERemainder(state.Heading - expected.Heading, 360), 0, 1);
                Require(state.Gear == expected.Gear, "Physics-step gear mismatch");
                maximumDistance = Math.Max(maximumDistance, distance);
            }
            Console.WriteLine($"  nominal={nominal:F1}, early shift={earlyShift}, {hz}/120 Hz: maximum sampled distance={maximumDistance:F6} m");
        }
    }
});
Check("Grade gravity, Neutral rollback, brake holding and symmetric gear hold", () =>
{
    foreach (int direction in new[] { -1, 1 })
    {
        var grade = new GroundGrade(direction * 20);
        var rolling = MovementModel.Step(new(), new(0, 0, 0), tuning, 1, grade).State;
        Require(rolling.Speed * direction < -1, "Neutral did not roll downhill");
        Near(MovementModel.Step(new(), new(0, 1, 0), tuning, 1, grade).State.Speed, 0);
        Require(MovementModel.Step(new(), new(0, 0.1, 0), tuning, 1, grade).State.Speed * direction < -1,
            "Insufficient braking incorrectly held");
        Near(MovementModel.Step(new(Gear: direction), new(0, 0, 0), tuning, 1, grade).State.Speed, 0);
        var uphill = MovementModel.Step(new(Speed: direction * 2, Gear: direction), new(1, 0, 0), tuning, 0.1, grade).State;
        var flat = MovementModel.Step(new(Speed: direction * 2, Gear: direction), new(1, 0, 0), tuning, 0.1).State;
        var downhill = MovementModel.Step(new(Speed: direction * 2, Gear: direction), new(1, 0, 0), tuning, 0.1,
            new GroundGrade(-direction * 20)).State;
        Require(uphill.Speed * direction < flat.Speed * direction && downhill.Speed * direction > flat.Speed * direction,
            "Grade acceleration comparison failed");
        var stopped = MovementModel.Step(new(Speed: direction * 0.1, Gear: direction), new(0, 0, 0), tuning, 2, grade).State;
        Near(stopped.Speed, 0);
        var selected = MovementModel.Step(rolling, new(0, 0, 0, direction), tuning, 0.1, grade);
        Require(selected.State.Gear == direction && selected.ShiftFeedback == null, "Rolling gear selection rejected");
        Near((selected.State.Speed - rolling.Speed) * direction, 0.6);
    }
});
Check("Grade overspeed suppresses propulsion and permits gravity to overwhelm recovery", () =>
{
    foreach (int direction in new[] { -1, 1 })
    {
        var state = new MovementState(Speed: direction * (tuning.SpeedLimit(direction) + 2), Gear: direction);
        var grade = new GroundGrade(-direction * 40);
        var coast = MovementModel.Step(state, new(0, 0, 0), tuning, 1, grade);
        var throttle = MovementModel.Step(state, new(1, 0, 0), tuning, 1, grade);
        Near(throttle.State.Speed, coast.State.Speed);
        Require(coast.State.Speed * direction > state.Speed * direction, "Gravity overspeed was clamped");
        var brake = MovementModel.Step(state, new(1, 1, 0), tuning, 1, new GroundGrade(-direction * 30));
        Require(brake.State.Speed * direction < state.Speed * direction, "Braking did not overcome grade");
    }
});
Check("Steep uphill slowing ramps from 30 to 45 degrees without changing downhill travel", () =>
{
    foreach (int direction in new[] { -1, 1 })
    foreach (var (degrees, extra) in new[] { (29.9, 0.0), (30.0, 0.0), (37.5, 0.75), (45.0, 1.5), (46.0, 1.5) })
    foreach (int gear in new[] { 0, direction })
    foreach (double brake in new[] { 0.0, 1.0 })
    {
        double resistance = gear == 0 ? (brake == 0 ? tuning.Resistance : tuning.Braking) :
            Math.Max(tuning.DownshiftSlowing, brake * tuning.Braking);
        var state = new MovementState(Speed: direction * 20, Gear: gear);
        double gravity = 9.8 * Math.Sin(degrees * Math.PI / 180);
        var uphill = MovementModel.Step(state, new(0, brake, 0), tuning, 0.1, new GroundGrade(direction * degrees));
        Near(uphill.State.Speed * direction, 20 - (gravity + resistance + extra) * 0.1, 1e-8);
        var downhill = MovementModel.Step(state, new(0, brake, 0), tuning, 0.1, new GroundGrade(-direction * degrees));
        Near(downhill.State.Speed * direction, 20 + (gravity - resistance) * 0.1, 1e-8);
    }
    var powered = MovementModel.Step(new(Speed: 7, Gear: 3), new(1, 0, 0), tuning, 0.1, new GroundGrade(37.5));
    Near(powered.State.Speed, 7 + (tuning.Acceleration * 0.96 - tuning.Resistance -
        9.8 * Math.Sin(37.5 * Math.PI / 180) - 0.75) * 0.1, 1e-8);
    foreach (int direction in new[] { -1, 1 })
    {
        var grade = new GroundGrade(direction * 45);
        Near(MovementModel.Step(new(Speed: direction * 0.1, Gear: direction), new(), tuning, 1, grade).State.Speed, 0);
        var rollback = MovementModel.Step(new(Speed: direction * 0.1), new(), tuning, 1, grade).State;
        Require(rollback.Speed * direction < -1, "Steep uphill slowing prevented Neutral downhill rollback");
    }
});
Check("Finite grade validation, exact flat path and ground travel projection", () =>
{
    foreach (var grade in new[] { new GroundGrade(double.NaN), new GroundGrade(90), new GroundGrade(0, -1) })
    {
        bool rejected = false;
        try { MovementModel.Step(new(), new(), tuning, 0.1, grade); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Invalid grade accepted");
    }
    var state = new MovementState(Speed: 2, Gear: 1);
    Require(MovementModel.Step(state, new(1, 0, 0), tuning, 0.1) ==
        MovementModel.Step(state, new(1, 0, 0), tuning, 0.1, new GroundGrade(0)), "Flat grade changed trajectory");
    var travel = MovementModel.Step(new(), new(), tuning, 1, new GroundGrade(20));
    Near(-travel.State.Z, travel.GroundTravel * Math.Cos(20 * Math.PI / 180));
});
Check("Ten-second terrain trajectories at 30/60/120 Hz including zero and cap transitions", () =>
{
    MovementState[] Trajectory(int hz)
    {
        var state = new MovementState(Gear: 1);
        var samples = new MovementState[10];
        for (int tick = 0; tick < hz * 10; tick++)
        {
            int second = tick / hz;
            var grade = new GroundGrade(second < 4 ? -30 : second < 6 ? 37.5 : second < 7 ? 45 : -20);
            var command = new DrivingCommand(second < 4 ? 1 : 0, second is >= 4 and < 7 ? 1 : 0,
                second < 2 ? 0 : 0.2, tick == 7 * hz ? -1 : 0);
            state = MovementModel.Step(state, command, tuning, 1.0 / hz, grade).State;
            if ((tick + 1) % hz == 0) samples[second] = state;
        }
        return samples;
    }
    var reference = Trajectory(120);
    Require(reference[2].Speed > tuning.FirstLimit, "Trajectory never crossed gear cap");
    Require(reference[6].Speed == 0 && reference[9].Gear == 0, "Zero/Neutral transitions not exercised");
    foreach (int hz in new[] { 30, 60 })
    {
        var samples = Trajectory(hz);
        for (int i = 0; i < 10; i++)
        {
            Near(samples[i].Speed, reference[i].Speed, 0.1);
            Near(Math.Sqrt(Math.Pow(samples[i].X - reference[i].X, 2) + Math.Pow(samples[i].Z - reference[i].Z, 2)), 0, 1);
            Near(Math.IEEERemainder(samples[i].Heading - reference[i].Heading, 360), 0, 1);
        }
    }
});
Check("Average VT restarts on 30 degrees, bogs in second and recovers in first", () =>
{
    var settings = tuning with { Acceleration = 1.5 };
    var grade = new GroundGrade(30);
    foreach (int hz in new[] { 30, 60, 120 })
    {
        var state = new MovementState(Gear: 1);
        for (int tick = 0; tick < hz * 10; tick++)
            state = MovementModel.Step(state, new(1, 0, 0), settings, 1.0 / hz, grade).State;
        Require(state.Speed * 3.6 is > 3 and < 4 && state.Z < -6, "First did not settle into a slow climb");
        var bog = MovementModel.Step(state, new(1, 0, 0, 1), settings, 0.4, grade).State;
        Require(bog.Gear == 2 && bog.Speed > 0 && bog.Speed < state.Speed, "Second did not bog under load");
        var recovery = MovementModel.Step(bog, new(1, 0, 0, -1), settings, 1, grade).State;
        Require(recovery.Gear == 1 && recovery.Speed > bog.Speed, "Downshift did not restore pulling force");
        Near(MovementModel.Step(bog, new(1, 0, 0), settings, 2, grade).State.Speed, 0);
        Near(MovementModel.Step(state, new(1, 1, 0), settings, 1, grade).State.Speed, 0);
        Near(MovementModel.Step(new(Gear: 1), new(0.5, 0, 0), settings, 1, grade).State.Speed, 0);
        Console.WriteLine($"  {hz} Hz, first on 30 degrees after 10 s: {state.Speed * 3.6:F3} km/h");
    }
});
Check("Decimal torque and mass scale launch, hill capacity and attainable speed", () =>
{
    var reference = tuning with { Acceleration = 1.5 };
    var stronger = reference with { TorqueRating = 14.5 };
    var heavier = reference with { Mass = 12.5 };
    double Launch(MovementTuning settings) => Run(new(Gear: 1), new(1, 0, 0), 30, settings: settings).Speed;
    Require(Launch(stronger) > Launch(reference) && Launch(heavier) < Launch(reference), "Incorrect launch scaling");
    Near(Launch(reference with { TorqueRating = 14.5, Mass = 14.5 }), Launch(reference));
    foreach (var settings in new[] { reference, stronger, heavier })
    {
        var top = Run(new(Speed: 14, Gear: 5), new(1, 0, 0), 1800, settings: settings);
        Near(top.Speed * 3.6, 100 * Math.Sqrt(settings.TorqueRating / settings.Mass));
    }
    Near(MovementModel.Step(new(Gear: 1), new(1, 0, 0), heavier, 1, new GroundGrade(30)).State.Speed, 0);
    foreach (var invalid in new[] { tuning with { Mass = 0 }, tuning with { Mass = double.NaN },
        tuning with { TorqueRating = 20.1 }, tuning with { TorqueRating = 0 } })
    {
        try { invalid.Validate(); }
        catch (ArgumentOutOfRangeException) { continue; }
        throw new InvalidOperationException("Invalid torque or mass accepted");
    }
});
Console.WriteLine($"{passed} movement checks passed. No hardware or handling-quality claim.");
