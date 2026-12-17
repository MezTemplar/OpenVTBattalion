using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using OpenVTBattalion.Controls;
using OpenVTBattalion.Simulation;

namespace OpenVTBattalion.Presentation;

internal sealed class CockpitController
{
    private readonly CockpitInput _input = new();
    private readonly double[] _axes = new double[CockpitSetup.AxisCount];
    private CockpitProfile? _profile;
    private CockpitSetup? _setup;
    private int _device = -1;
    private string? _identity;
    private string _message = "";
    private int _buttons;

    private static string Identity(int id) => $"{Input.GetJoyGuid(id)}:{Input.GetJoyName(id)}";
    private string ProfilePath => ProjectSettings.GlobalizePath($"user://cockpit-{_identity!.Sha256Text()}.json");

    public void Clear() => _input.Clear();

    public void Disconnect(long device, bool connected)
    {
        if (connected || device != _device) return;
        Clear();
        _device = -1;
        _setup = null;
        _profile = null;
        _buttons = 0;
    }

    public void Select(bool cycle = false)
    {
        Clear();
        var devices = Input.GetConnectedJoypads().Where(id => !Input.IsJoyKnown(id)).ToArray();
        if (devices.Length == 0) return;
        int id;
        if (cycle) id = devices[(Array.IndexOf(devices, _device) + 1) % devices.Length];
        else if (_identity != null)
        {
            id = Array.FindIndex(devices, candidate => Identity(candidate) == _identity);
            if (id < 0) return;
            id = devices[id];
        }
        else
        {
            id = devices.FirstOrDefault(candidate => Input.GetJoyName(candidate).Contains("Teensy", StringComparison.OrdinalIgnoreCase), devices[0]);
        }
        _device = id;
        _identity = Identity(id);
        _buttons = 0;
        _profile = null;
        _message = "";
        try
        {
            if (File.Exists(ProfilePath))
            {
                var saved = JsonSerializer.Deserialize<CockpitProfile>(File.ReadAllText(ProfilePath));
                if (saved is { Valid: true }) _profile = saved;
                else _message = "Invalid saved calibration. Please recalibrate.";
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            _message = "Could not load calibration. Please recalibrate.";
        }
        _setup = _profile == null ? new CockpitSetup() : null;
    }

    public void Recalibrate()
    {
        if (_device < 0) return;
        Clear();
        _setup = new CockpitSetup();
        _message = "";
    }

    private void Poll()
    {
        for (int i = 0; i < _axes.Length; i++) _axes[i] = Input.GetJoyAxis(_device, (JoyAxis)i);
        _buttons = 0;
        for (int i = 0; i < 7; i++)
            if (Input.IsJoyButtonPressed(_device, (JoyButton)(39 + i))) _buttons |= 1 << i;
    }

    private bool Connected() => _device >= 0 && Input.GetConnectedJoypads().Contains(_device) &&
        !Input.IsJoyKnown(_device) && Identity(_device) == _identity;

    public void Capture()
    {
        if (_setup == null || !Connected()) return;
        Poll();
        _message = _setup.Capture(_axes);
        if (_setup.Profile is not { } profile) return;
        _profile = profile;
        _setup = null;
        Clear();
        try
        {
            File.WriteAllText(ProfilePath, JsonSerializer.Serialize(profile));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _message = "Calibration active, but not saved to disk.";
        }
    }

    public DrivingCommand Read(double deadZone)
    {
        if (_device >= 0 && !Connected()) Disconnect(_device, false);
        if (_device < 0) Select();
        if (_device < 0) return default;
        Poll();
        return _setup == null && _profile != null ? _input.Read(_profile, _axes, _buttons, deadZone) : default;
    }

    public string Status()
    {
        if (_device < 0) return "Waiting for raw cockpit joystick | F4 choose device";
        string lever = CockpitInput.Gear(_buttons) switch { -1 => "R", 0 => "N", int gear => gear.ToString(), null => "?" };
        string header = $"Device {_device}: {Input.GetJoyName(_device)} | Lever {lever}";
        if (_setup != null)
            return $"{header}\nSetup {_setup.Step + 1}/5: {_setup.Prompt}, then Enter | C restart\n{_message}";
        string state = lever == "?" ? "Check lever (buttons 39–45)" :
            _input.Armed ? "Ready" : "Center steering and release both pedals";
        return $"{header}\nSteer {_profile!.Left.Id} | Brake {_profile.Brake.Id} | Accel {_profile.Accelerator.Id} | {state} | C recalibrate\n{_message}";
    }
}
