using System;
using System.Linq;
using Godot;
using OpenVTBattalion.Controls;
using OpenVTBattalion.Simulation;

namespace OpenVTBattalion.Presentation;

public partial class MovementExperiment : Node3D
{
    public enum ControlSource { Keyboard, Gamepad, CockpitController }

    [Export] public Vector3 NosePosition { get; set; } = new(0, 18, -3.1f);
    [Export(PropertyHint.Range, "40,110")] public float CameraFov { get; set; } = 75;
    [Export] public double PresetAAcceleration { get; set; } = 1;
    [Export] public double PresetBAcceleration { get; set; } = 1.5;
    [Export] public double Braking { get; set; } = 6;
    [Export] public double Resistance { get; set; } = 0.25;
    [Export] public double DownshiftSlowing { get; set; } = 3;
    [Export] public double RestTurnRate { get; set; } = 15;
    [Export] public double FastTurnRate { get; set; } = 5;
    [Export] public double TurnResponse { get; set; } = 30;
    [Export] public double ReverseKmh { get; set; } = 15;
    [Export] public double FirstKmh { get; set; } = 10;
    [Export] public double SecondKmh { get; set; } = 20;
    [Export] public double ThirdKmh { get; set; } = 35;
    [Export] public double FourthKmh { get; set; } = 50;
    [Export] public double FifthKmh { get; set; } = 100;
    [Export] public ControlSource Source { get; set; } = ControlSource.Keyboard;
    [Export] public int DeviceId { get; set; }
    [Export] public JoyAxis CockpitControllerPedalAxis { get; set; } = JoyAxis.RightX;
    [Export] public JoyAxis CockpitControllerSteeringAxis { get; set; } = JoyAxis.LeftX;
    [Export] public JoyButton CockpitControllerDownButton { get; set; } = JoyButton.LeftShoulder;
    [Export] public JoyButton CockpitControllerUpButton { get; set; } = JoyButton.RightShoulder;
    [Export] public double AxisDeadZone { get; set; } = 0.05;

    public MovementState State { get; private set; } = new(X: 30);
    private MovementTuning _tuning = new();
    private readonly DrivingInput _input = new();
    private CharacterBody3D _body = null!;
    private Camera3D _camera = null!;
    private Label _hud = null!;
    private string _feedback = "Provisional tuning - human comparison pending";
    private double _feedbackSeconds = 4;
    private bool _focused = true;
    private bool _presetB;
    private double _elapsed;
    private double? _accelerationStart;
    private double? _brakeStartZ;
    private double _brakeStartSpeed;
    private double _previousBrake;
    private bool _crossedMarkerTwo;
    private bool _coastal;

    public override void _Ready()
    {
        _tuning = CreateTuning(false);
        CreateTuning(true).Validate();
        _ = DrivingInput.CenteredAxis(0, AxisDeadZone);
        if (!float.IsFinite(CameraFov) || CameraFov is < 40 or > 110 || !NosePosition.IsFinite())
            throw new ArgumentOutOfRangeException(nameof(CameraFov), "Camera configuration is invalid.");
        _coastal = GetNodeOrNull<NiwahamaCanyon>("Coast") != null;
        if (!_coastal) BuildCourse();
        BuildVehicleAndHud();
        Reset();
        GD.Print(_coastal ? "OpenVTBattalion: Niwahama Canyon ready." :
            "OpenVTBattalion: movement experiment ready. 20 m VT; four 8 x 8 x 16 m markers; 200 m spacing.");
    }

    private MovementTuning CreateTuning(bool presetB)
    {
        var tuning = new MovementTuning
        {
            Acceleration = presetB ? PresetBAcceleration : PresetAAcceleration,
            Braking = Braking, Resistance = Resistance, DownshiftSlowing = DownshiftSlowing,
            RestTurnRate = RestTurnRate, FastTurnRate = FastTurnRate, TurnResponse = TurnResponse,
            ReverseLimit = ReverseKmh / 3.6, FirstLimit = FirstKmh / 3.6, SecondLimit = SecondKmh / 3.6,
            ThirdLimit = ThirdKmh / 3.6, FourthLimit = FourthKmh / 3.6, FifthLimit = FifthKmh / 3.6
        };
        tuning.Validate();
        return tuning;
    }

    private void BuildCourse()
    {
        AddBox(this, "Ground", new(1400, 2, 2000), new(0, -1, -300), new(0.15f, 0.2f, 0.17f), true);
        for (int i = 0; i < 4; i++)
        {
            var marker = AddBox(this, $"Marker{i + 1}", new(8, 8, 16), new(0, 4, -200 * i),
                new(0.8f, 0.48f + i * 0.08f, 0.15f), true);
            marker.AddChild(new Label3D
            {
                Name = "Number", Text = $"{i + 1}", Position = new(0, 6, 0),
                FontSize = 180, PixelSize = 0.02f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
            });
        }
        AddChild(new DirectionalLight3D { Name = "Sun", RotationDegrees = new(-55, -30, 0), LightEnergy = 1.2f });
    }

    private void BuildVehicleAndHud()
    {
        _body = new CharacterBody3D { Name = "VT", FloorSnapLength = 0.3f };
        AddChild(_body);
        _body.AddChild(new CollisionShape3D
        {
            Name = "HullCollision", Shape = new BoxShape3D { Size = new(6, 20, 6) }, Position = new(0, 10, 0)
        });
        AddBox(_body, "PlaceholderHull", new(6, 20, 6), new(0, 10, 0), new(0.32f, 0.4f, 0.52f), false);
        _camera = new Camera3D
        {
            Name = "NoseCamera", Position = NosePosition, Fov = CameraFov, Current = true, Near = 0.1f, Far = 2500
        };
        if (_coastal)
        {
            _camera.Far = 5000;
            _camera.RotationDegrees = new(-9, 0, 0);
        }
        _body.AddChild(_camera);
        var layer = new CanvasLayer { Name = "Interface" };
        AddChild(layer);
        var panel = new PanelContainer { Name = "Panel", Position = new(12, 12), MouseFilter = Control.MouseFilterEnum.Ignore };
        layer.AddChild(panel);
        _hud = new Label { Name = "Status", MouseFilter = Control.MouseFilterEnum.Ignore };
        _hud.AddThemeFontSizeOverride("font_size", 18);
        panel.AddChild(_hud);
    }

    private static Node3D AddBox(Node3D parent, string name, Vector3 size, Vector3 position, Color color, bool collision)
    {
        Node3D box = collision ? new StaticBody3D() : new Node3D();
        box.Name = name;
        box.Position = position;
        parent.AddChild(box);
        box.AddChild(new MeshInstance3D
        {
            Name = "Mesh", Mesh = new BoxMesh { Size = size },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color }
        });
        if (collision)
            box.AddChild(new CollisionShape3D { Name = "Collision", Shape = new BoxShape3D { Size = size } });
        return box;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut)
        {
            _focused = false;
            _input.Clear();
        }
        else if (what == NotificationApplicationFocusIn)
            _focused = true;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
            return;
        switch (key.PhysicalKeycode)
        {
            case Key.F1: SelectSource(ControlSource.Keyboard); break;
            case Key.F2: SelectSource(ControlSource.Gamepad); break;
            case Key.F3: SelectSource(ControlSource.CockpitController); break;
            case Key.F4:
                var devices = Input.GetConnectedJoypads();
                if (devices.Count == 0) Feedback("No controller connected");
                else
                {
                    int index = devices.IndexOf(DeviceId);
                    DeviceId = devices[(index + 1) % devices.Count];
                    _input.Clear();
                    Feedback($"Selected device {DeviceId}: {Input.GetJoyName(DeviceId)}; release driving controls");
                }
                break;
            case Key.R: Reset(); break;
            case Key.P:
                if (Math.Abs(State.Speed) > _tuning.StoppedThreshold) Feedback("Stop before switching preset");
                else
                {
                    _presetB = !_presetB;
                    _tuning = CreateTuning(_presetB);
                    Reset();
                    Feedback($"Preset {(_presetB ? "B" : "A")} - reset to identical start; release controls");
                }
                break;
        }
    }

    private void SelectSource(ControlSource source)
    {
        if (Math.Abs(State.Speed) > _tuning.StoppedThreshold)
        {
            Feedback("Stop before switching control source");
            return;
        }
        Source = source;
        _input.Clear();
        Feedback($"{source} selected; release driving controls to arm");
    }

    public void Reset()
    {
        var spawn = _coastal ? NiwahamaCanyon.Spawn : new Vector3(30, 0, 0);
        State = new(X: spawn.X, Z: spawn.Z);
        _body.Position = spawn;
        _body.Rotation = Vector3.Zero;
        _body.Velocity = Vector3.Zero;
        _input.Clear();
        _elapsed = 0;
        _accelerationStart = null;
        _brakeStartZ = null;
        _previousBrake = 0;
        _crossedMarkerTwo = false;
        Feedback(_coastal ? "Beach landing | Neutral | Release controls, then E for first gear" :
            "Reset: marker 1, lane x=30 m, Neutral; release driving controls");
    }

    private DrivingCommand ReadCommand()
    {
        bool available = _focused && (Source == ControlSource.Keyboard || Input.GetConnectedJoypads().Contains(DeviceId));
        if (!available)
            return _input.Read(0, 0, 0, false, false, false);
        if (Source == ControlSource.Keyboard)
            return _input.Read(Input.IsPhysicalKeyPressed(Key.W) ? 1 : 0, Input.IsPhysicalKeyPressed(Key.S) ? 1 : 0,
                (Input.IsPhysicalKeyPressed(Key.D) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.A) ? 1 : 0),
                Input.IsPhysicalKeyPressed(Key.Q), Input.IsPhysicalKeyPressed(Key.E));
        double steering;
        double accelerator;
        double brake;
        JoyButton down;
        JoyButton up;
        if (Source == ControlSource.Gamepad)
        {
            accelerator = Math.Clamp(Input.GetJoyAxis(DeviceId, JoyAxis.TriggerRight), 0, 1);
            brake = Math.Clamp(Input.GetJoyAxis(DeviceId, JoyAxis.TriggerLeft), 0, 1);
            steering = DrivingInput.CenteredAxis(Input.GetJoyAxis(DeviceId, JoyAxis.LeftX), AxisDeadZone);
            down = JoyButton.LeftShoulder;
            up = JoyButton.RightShoulder;
        }
        else
        {
            (accelerator, brake) = DrivingInput.CockpitControllerPedals(Input.GetJoyAxis(DeviceId, CockpitControllerPedalAxis), AxisDeadZone);
            steering = DrivingInput.CenteredAxis(Input.GetJoyAxis(DeviceId, CockpitControllerSteeringAxis), AxisDeadZone);
            down = CockpitControllerDownButton;
            up = CockpitControllerUpButton;
        }
        return _input.Read(accelerator, brake, steering, Input.IsJoyButtonPressed(DeviceId, down), Input.IsJoyButtonPressed(DeviceId, up));
    }

    public override void _PhysicsProcess(double delta)
    {
        var command = ReadCommand();
        var previous = State;
        var result = MovementModel.Step(previous, command, _tuning, delta);
        var next = result.State;
        _body.RotationDegrees = new(0, -(float)next.Heading, 0);
        float vertical = _body.IsOnFloor() ? 0 : _body.Velocity.Y - 9.8f * (float)delta;
        _body.Velocity = new((float)((next.X - previous.X) / delta), vertical, (float)((next.Z - previous.Z) / delta));
        _body.MoveAndSlide();
        // Floor contact is expected. Replacing speed with post-slide velocity there used the
        // tick's average travel and halved acceleration and braking. Only a blocking obstacle does that.
        double speed = next.Speed;
        for (int i = 0; i < _body.GetSlideCollisionCount(); i++)
        {
            if (Math.Abs(_body.GetSlideCollision(i).GetNormal().Y) < 0.7f)
            {
                speed = _body.Velocity.Dot(-_body.Transform.Basis.Z);
                break;
            }
        }
        State = next with { X = _body.Position.X, Z = _body.Position.Z, Speed = speed };
        if (result.ShiftFeedback != null) Feedback(result.ShiftFeedback);
        _elapsed += delta;
        _feedbackSeconds = Math.Max(0, _feedbackSeconds - delta);
        if (!_coastal) RecordMeasurements(command, previous);
        UpdateHud(command);
    }

    private void RecordMeasurements(DrivingCommand command, MovementState previous)
    {
        if (State.Gear != previous.Gear)
            GD.Print($"Movement observation: preset={(_presetB ? "B" : "A")}, source={Source}, shift={previous.Gear}->{State.Gear}, shift-speed={previous.Speed * 3.6:F3} km/h, t={_elapsed:F3} s");
        if (_accelerationStart == null && command.Accelerator > 0 && command.Brake == 0 && State.Gear > 0)
            _accelerationStart = _elapsed;
        if (_accelerationStart != null && previous.Speed < ThirdKmh / 3.6 && State.Speed >= ThirdKmh / 3.6)
        {
            GD.Print($"Movement observation: preset={(_presetB ? "B" : "A")}, source={Source}, target={ThirdKmh:F1} km/h, acceleration elapsed={_elapsed - _accelerationStart:F3} s");
            _accelerationStart = null;
        }
        if (!_crossedMarkerTwo && previous.Z > -200 && State.Z <= -200)
        {
            _crossedMarkerTwo = true;
            Feedback("Marker 2 plane: release accelerator and apply full brake", 5);
            GD.Print($"Movement observation: marker 2 crossing speed={State.Speed * 3.6:F3} km/h, t={_elapsed:F3} s");
        }
        if (command.Brake > 0 && _previousBrake == 0 && Math.Abs(previous.Speed) > _tuning.StoppedThreshold)
        {
            _brakeStartZ = previous.Z;
            _brakeStartSpeed = previous.Speed;
        }
        if (_brakeStartZ != null && State.Speed == 0)
        {
            GD.Print($"Movement observation: preset={(_presetB ? "B" : "A")}, source={Source}, brake-onset={_brakeStartSpeed * 3.6:F3} km/h, longitudinal stopping distance={Math.Abs(State.Z - _brakeStartZ.Value):F3} m, heading={State.Heading:F3} deg");
            _brakeStartZ = null;
        }
        _previousBrake = command.Brake;
    }

    private void UpdateHud(DrivingCommand command)
    {
        string gear = State.Gear switch { -1 => "R", 0 => "N", 5 => "5 (wheel mode)", _ => State.Gear.ToString() };
        string sourceName = Source == ControlSource.CockpitController ? "Cockpit controller" : Source.ToString();
        string device = Source == ControlSource.Keyboard ? "W/S pedals, A/D steering, Q/E shifts" :
            Input.GetConnectedJoypads().Contains(DeviceId) ? $"Device {DeviceId}: {Input.GetJoyName(DeviceId)}" : $"Device {DeviceId}: unavailable";
        string cockpitController = Source == ControlSource.CockpitController ?
            $"\nZ=axis {(int)CockpitControllerPedalAxis}, X=axis {(int)CockpitControllerSteeringAxis}" : "";
        string title = _coastal ? "NIWAHAMA CANYON" : "MOVEMENT EXPERIMENT";
        _hud.Text = $"{title} | Preset {(_presetB ? "B" : "A")} (nominal {_tuning.Acceleration:F1} m/s²)\n" +
            $"Speed {State.Speed * 3.6:F1} km/h | Gear {gear} | Heading {State.Heading:F1}°\n" +
            $"{sourceName}: {device}{cockpitController}\n" +
            $"Accelerator {command.Accelerator:F2} | Brake {command.Brake:F2} | Steering {command.Steering:F2}\n" +
            (_coastal ? $"East {State.X:F0} m | North {-State.Z:F0} m | Elevation {_body.Position.Y:F0} m\n" :
                $"Lane x=30 m | Travel from marker 1: {-State.Z:F1} m | Marker 2: 200 m\n") +
            "F1 keyboard | F2 gamepad | F3 cockpit controller | F4 next device | P preset | R reset\n" +
            (_focused ? "" : "FOCUS LOST: commands cleared\n") +
            (_feedbackSeconds > 0 ? _feedback : "Launch in 1; shift near each gear limit. Slightly early 5th still pulls. Bogged? Shift down.");
    }

    private void Feedback(string message, double seconds = 3)
    {
        _feedback = message;
        _feedbackSeconds = seconds;
    }
}
