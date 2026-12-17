using System;
using OpenVTBattalion.Simulation;

namespace OpenVTBattalion.Controls;

public readonly record struct CockpitAxis(
    [property: System.Text.Json.Serialization.JsonRequired] int Id,
    [property: System.Text.Json.Serialization.JsonRequired] double Rest,
    [property: System.Text.Json.Serialization.JsonRequired] double Full)
{
    public bool Valid => Id is >= 0 and < CockpitSetup.AxisCount && Rest is >= -1 and <= 1 &&
        Full is >= -1 and <= 1 && Math.Abs(Full - Rest) >= CockpitSetup.MinTravel;

    public double Demand(ReadOnlySpan<double> axes, double deadZone) =>
        DrivingInput.CenteredAxis(Math.Clamp((axes[Id] - Rest) / (Full - Rest), 0, 1), deadZone);
}

public sealed record CockpitProfile(CockpitAxis Left, CockpitAxis Right, CockpitAxis Brake, CockpitAxis Accelerator)
{
    public bool Valid => Left.Valid && Right.Valid && Brake.Valid && Accelerator.Valid &&
        Left.Id == Right.Id && Left.Rest == Right.Rest && (Left.Full - Left.Rest) * (Right.Full - Right.Rest) < 0 &&
        Brake.Id != Left.Id && Accelerator.Id != Left.Id && Brake.Id != Accelerator.Id;
}

public sealed class CockpitSetup
{
    public const int AxisCount = 10;
    internal const double MinTravel = 0.25;
    private readonly double[] _rest = new double[AxisCount];
    private CockpitAxis _left, _right, _brake;
    public int Step { get; private set; }
    public CockpitProfile? Profile { get; private set; }
    public string Prompt => Step switch
    {
        0 => "Center steering and release both pedals",
        1 => "Hold steering fully LEFT",
        2 => "Hold steering fully RIGHT",
        3 => "Center steering; fully press only the MIDDLE brake pedal",
        _ => "Release brake; fully press only the RIGHT accelerator pedal"
    };

    public string Capture(ReadOnlySpan<double> axes)
    {
        if (axes.Length != AxisCount || Profile != null) throw new InvalidOperationException();
        foreach (double value in axes)
            if (!(value is >= -1 and <= 1)) return "Invalid axis reading";
        if (Step == 0)
        {
            axes.CopyTo(_rest);
            Step++;
            return "";
        }
        int id = -1;
        for (int i = 0; i < axes.Length; i++)
        {
            if (Math.Abs(axes[i] - _rest[i]) < MinTravel) continue;
            if (id != -1) return "More than one axis moved. Return other controls to rest";
            id = i;
        }
        if (id == -1) return "No clear movement. Hold the requested control at full travel";
        var axis = new CockpitAxis(id, _rest[id], axes[id]);
        switch (Step)
        {
            case 1: _left = axis; break;
            case 2:
                if (id != _left.Id || (_left.Full - _left.Rest) * (axis.Full - axis.Rest) >= 0)
                    return "Use the opposite end of the same steering axis";
                _right = axis;
                break;
            case 3:
                if (id == _left.Id) return "Brake must be separate from steering";
                _brake = axis;
                break;
            case 4:
                if (id == _left.Id || id == _brake.Id) return "Accelerator must be a separate axis";
                Profile = new CockpitProfile(_left, _right, _brake, axis);
                break;
        }
        Step++;
        return "";
    }
}

public sealed class CockpitInput
{
    public bool Armed { get; private set; }
    public void Clear() => Armed = false;

    // Each detent holds one button. No button (or two during a transition) is not Neutral.
    public static int? Gear(int buttons) => buttons switch
    {
        1 => -1, 2 => 0, 4 => 1, 8 => 2, 16 => 3, 32 => 4, 64 => 5, _ => null
    };

    public DrivingCommand Read(CockpitProfile profile, ReadOnlySpan<double> axes, int buttons, double deadZone)
    {
        if (!profile.Valid || axes.Length != CockpitSetup.AxisCount ||
            !double.IsFinite(axes[profile.Left.Id]) || !double.IsFinite(axes[profile.Brake.Id]) ||
            !double.IsFinite(axes[profile.Accelerator.Id]))
        {
            Clear();
            return default;
        }
        int? gear = Gear(buttons);
        double steering = profile.Right.Demand(axes, deadZone) - profile.Left.Demand(axes, deadZone);
        double brake = profile.Brake.Demand(axes, deadZone);
        double accelerator = profile.Accelerator.Demand(axes, deadZone);
        if (!Armed)
        {
            if (!gear.HasValue || steering != 0 || brake != 0 || accelerator != 0) return default;
            Armed = true;
        }
        return new DrivingCommand(gear.HasValue ? accelerator : 0, brake, steering, SelectedGear: gear);
    }
}
