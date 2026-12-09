using System;
using OpenVTBattalion.Simulation;

namespace OpenVTBattalion.Controls;

public sealed class DrivingInput
{
    private bool _down;
    private bool _up;
    private bool _needsRelease;

    public void Clear()
    {
        _needsRelease = true;
        _down = false;
        _up = false;
    }

    public DrivingCommand Read(double accelerator, double brake, double steering, bool down, bool up, bool available = true)
    {
        if (!available)
        {
            Clear();
            return default;
        }
        if (!double.IsFinite(accelerator) || accelerator is < 0 or > 1 ||
            !double.IsFinite(brake) || brake is < 0 or > 1 ||
            !double.IsFinite(steering) || steering is < -1 or > 1)
            throw new ArgumentOutOfRangeException(nameof(accelerator), "Input demands must be finite and normalized.");
        if (_needsRelease)
        {
            _needsRelease = accelerator != 0 || brake != 0 || steering != 0 || down || up;
            _down = down;
            _up = up;
            return default;
        }
        int shift = (up && !_up ? 1 : 0) - (down && !_down ? 1 : 0);
        _down = down;
        _up = up;
        return new DrivingCommand(accelerator, brake, steering, shift);
    }

    public static double CenteredAxis(double value, double deadZone = 0.05)
    {
        if (!double.IsFinite(value) || value is < -1 or > 1 || !double.IsFinite(deadZone) || deadZone is < 0 or >= 1)
            throw new ArgumentOutOfRangeException(nameof(value));
        return Math.Abs(value) <= deadZone ? 0 : Math.CopySign((Math.Abs(value) - deadZone) / (1 - deadZone), value);
    }

    public static (double Accelerator, double Brake) CockpitControllerPedals(double z, double deadZone = 0.05)
    {
        double demand = CenteredAxis(z, deadZone);
        return (Math.Max(0, -demand), Math.Max(0, demand));
    }
}
