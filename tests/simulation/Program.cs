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
Check("Direction gating cannot be bypassed through Neutral and does not queue", () =>
{
    var neutral = MovementModel.Step(new(Speed: 2, Gear: 1), new(0, 0, 0, -1), tuning, 0.01).State;
    var blocked = MovementModel.Step(neutral, new(0, 0, 0, -1), tuning, 0.01);
    Require(blocked.ShiftFeedback != null && blocked.State.Gear == 0, "Reverse was not rejected");
    var stopped = Run(blocked.State, new(0, 1, 0), 120);
    Require(stopped.Gear == 0, "Rejected shift was queued");
    Require(MovementModel.Step(stopped, new(0, 0, 0, -1), tuning, 0.01).State.Gear == -1, "Fresh request did not engage Reverse");
    var reverseNeutral = new MovementState(Speed: -2, Gear: 0);
    Require(MovementModel.Step(reverseNeutral, new(0, 0, 0, 1), tuning, 0.01).ShiftFeedback != null, "Forward was not rejected");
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
Check("Cockpit controller dead zone, direction, and normalized endpoints", () =>
{
    foreach (double z in new[] { -0.05, 0, 0.05 })
    {
        var pedals = DrivingInput.CockpitControllerPedals(z);
        Near(pedals.Accelerator, 0); Near(pedals.Brake, 0);
    }
    Near(DrivingInput.CockpitControllerPedals(-1).Accelerator, 1);
    Near(DrivingInput.CockpitControllerPedals(1).Brake, 1);
    Near(DrivingInput.CockpitControllerPedals(-0.525).Accelerator, 0.5);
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
    var keyboard = new DrivingInput(); var gamepad = new DrivingInput(); var cockpitController = new DrivingInput();
    MovementState a = new(), b = new(), c = new();
    for (int i = 0; i < 600; i++)
    {
        double accelerator = i < 300 ? 1 : 0, brake = i >= 300 ? 1 : 0;
        var pedals = DrivingInput.CockpitControllerPedals(i < 300 ? -1 : 1);
        a = MovementModel.Step(a, keyboard.Read(accelerator, brake, 0, false, i == 0), tuning, 1.0 / 60).State;
        b = MovementModel.Step(b, gamepad.Read(accelerator, brake, 0, false, i == 0), tuning, 1.0 / 60).State;
        c = MovementModel.Step(c, cockpitController.Read(pedals.Accelerator, pedals.Brake, 0, false, i == 0), tuning, 1.0 / 60).State;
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
Console.WriteLine($"{passed} movement checks passed. No hardware or handling-quality claim.");
