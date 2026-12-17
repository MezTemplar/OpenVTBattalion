using System;
using System.Linq;
using Godot;
using OpenVTBattalion.Controls;
using OpenVTBattalion.Simulation;
using TokisanGames;

namespace OpenVTBattalion.Presentation;

public partial class MovementExperiment : Node3D
{
    public enum ControlSource { Keyboard, Gamepad, CockpitController }
    public enum CourseKind { Flat, Terrain }

    [Export] public CourseKind Course { get; set; }
    [Export] public double ClimbLimit { get; set; } = 45;
    [Export] public double WaterDepthLimit { get; set; } = 2;
    [Export] public double WaterElevation { get; set; }

    [Export] public Vector3 NosePosition { get; set; } = new(0, 18, -3.1f);
    [Export(PropertyHint.Range, "40,110")] public float CameraFov { get; set; } = 75;
    [Export(PropertyHint.Range, "0.1,20,0.1")] public double TorqueRating { get; set; } = 10;
    [Export] public double Mass { get; set; } = 10;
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
    [Export] public double AxisDeadZone { get; set; } = 0.05;

    private readonly CockpitController _cockpit = new();

    public MovementState State { get; private set; } = new(X: 30);
    private MovementTuning _tuning = new();
    private readonly DrivingInput _input = new();
    private CharacterBody3D _body = null!;
    private Camera3D _camera = null!;
    private AudioStreamPlayer _motor = null!;
    private Label _hud = null!;
    private string _feedback = "Provisional tuning - human comparison pending";
    private double _feedbackSeconds = 4;
    private bool _focused = true;
    private bool _presetB = true;
    private double _elapsed;
    private double? _accelerationStart;
    private double? _brakeStartZ;
    private double _brakeStartSpeed;
    private double _previousBrake;
    private bool _crossedMarkerTwo;
    private Terrain3D? _terrain;
    private TerrainContact? _contact;
    public TerrainSupport Support { get; private set; }
    public string BoundaryFeedback { get; private set; } = "";
    public Vector3 BodyPosition => _body.Position;
    public bool Grounded => _body.IsOnFloor();
    private double _groundPath;

    public override void _Ready()
    {
        _tuning = CreateTuning(_presetB);
        CreateTuning(!_presetB).Validate();
        _ = DrivingInput.CenteredAxis(0, AxisDeadZone);
        if (!float.IsFinite(CameraFov) || CameraFov is < 40 or > 110 || !NosePosition.IsFinite())
            throw new ArgumentOutOfRangeException(nameof(CameraFov), "Camera configuration is invalid.");
        if (!double.IsFinite(ClimbLimit) || ClimbLimit is <= 0 or >= 89 ||
            !double.IsFinite(WaterDepthLimit) || WaterDepthLimit < 0 || !double.IsFinite(WaterElevation))
            throw new ArgumentOutOfRangeException(nameof(ClimbLimit), "Terrain settings must be finite and valid.");
        BuildCourse();
        _motor = MotorSound.CreatePlayer();
        AddChild(_motor);
        Input.JoyConnectionChanged += _cockpit.Disconnect;
        Reset();
        GD.Print(_coastal ? "OpenVTBattalion: Niwahama Canyon ready." :
            "OpenVTBattalion: movement experiment ready. 20 m VT; four 8 x 8 x 16 m markers; 200 m spacing.");
    }

    private MovementTuning CreateTuning(bool presetB)
    {
        var tuning = new MovementTuning
        {
            TorqueRating = TorqueRating, Mass = Mass,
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
        if (Course == CourseKind.Flat)
            AddBox(this, "Ground", new(1400, 2, 2000), new(0, -1, -300), new(0.15f, 0.2f, 0.17f), true);
        else
        {
            _terrain = Terrain3D.Bind(GetNode<Node3D>("Terrain"));
            _terrain.ShowColormap = true;
            if (_terrain.Version != "1.1.0" || _terrain.Data.GetRegionCount() == 0)
                throw new InvalidOperationException("Pinned Terrain3D and stored course regions are required.");
            _contact = new TerrainContact(_terrain, ClimbLimit, WaterDepthLimit, WaterElevation);
            for (int i = 0; i < 6; i++)
                AddChild(new Label3D
                {
                    Text = $"{new[] { 2, 5, 10, 29, 30, 31 }[i]} degree hill\nEnter uphill along -Z at x=180",
                    Position = new(180, 12, -80 - 200 * i), FontSize = 80, PixelSize = 0.03f,
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
                });
            AddChild(new Label3D { Text = "Beach: follow x=30 toward -Z\nWater at y=0; maximum depth 2 m",
                Position = new(30, 12, -1350), FontSize = 90, PixelSize = 0.03f,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
            AddChild(new MeshInstance3D
            {
                Name = "Water", Position = new(128, (float)WaterElevation, -1800),
                Mesh = new PlaneMesh { Size = new(760, 490) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.08f, 0.3f, 0.48f), Roughness = 0.35f }
            });
        }
        for (int i = 0; i < 4; i++)
        {
            var marker = AddBox(this, $"Marker{i + 1}", new(8, 8, 16), new(0, Course == CourseKind.Flat ? 4 : 10, -200 * i),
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
        if (_terrain is not null)
        {
            _terrain.SetCamera(_camera);
            _terrain.CollisionTarget = _body;
            _terrain.CollisionMode = Terrain3DCollision.CollisionMode.DynamicGame;
            _body.FloorMaxAngle = Mathf.DegToRad(89);
        }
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

    public override void _ExitTree() => Input.JoyConnectionChanged -= _cockpit.Disconnect;

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut)
        {
            _focused = false;
            _cockpit.Clear();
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
            case Key.C when Source == ControlSource.CockpitController:
                if (Math.Abs(State.Speed) > _tuning.StoppedThreshold) Feedback("Stop before calibrating");
                else _cockpit.Recalibrate();
                break;
            case Key.Enter or Key.KpEnter when Source == ControlSource.CockpitController && _focused:
                _cockpit.Capture();
                break;
            case Key.F4 when Source == ControlSource.CockpitController:
                if (Math.Abs(State.Speed) > _tuning.StoppedThreshold) Feedback("Stop before changing device");
                else _cockpit.Select(cycle: true);
                break;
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
            case Key.T:
                if (Math.Abs(State.Speed) > _tuning.StoppedThreshold) Feedback("Stop before changing course");
                else
                {
                    var error = GetTree().ChangeSceneToFile(Course == CourseKind.Flat ?
                        "res://scenes/worlds/TerrainDrivingExperiment.tscn" : "res://scenes/worlds/MovementExperiment.tscn");
                    if (error != Error.Ok) GD.PushError($"Course selection failed: {error}");
                }
                break;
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
        _cockpit.Clear();
        _input.Clear();
        Feedback($"{source} selected; release driving controls to arm");
    }

    public void Reset()
    {
        _cockpit.Clear();
        float height = 0;
        if (_contact is not null)
        {
            if (!_contact.Sample(new(30, 0, 0), 0, out var support, out var reason) || support.Depth > 0 || support.Slope > 0.1)
            {
                BoundaryFeedback = $"Reset unavailable: dry flat spawn required. {reason} Restore terrain near (30,0).";
                GD.PushError(BoundaryFeedback);
                _body.Velocity = Vector3.Zero;
                State = State with { Speed = 0 };
                _input.Clear();
                SetPhysicsProcess(false);
                return;
            }
            Support = support;
            height = (float)support.Height + 0.02f;
        }
        State = new(X: 30);
        _body.Position = new(30, height, 0);
        _body.Rotation = Vector3.Zero;
        _body.Velocity = Vector3.Zero;
        _input.Clear();
        _elapsed = 0;
        _accelerationStart = null;
        _brakeStartZ = null;
        _previousBrake = 0;
        _crossedMarkerTwo = false;
        _groundPath = 0;
        BoundaryFeedback = "";
        SetPhysicsProcess(true);
        Feedback("Reset: marker 1, lane x=30 m, Neutral; release driving controls");
    }

    private DrivingCommand ReadCommand()
    {
        if (Source == ControlSource.CockpitController)
            return _focused ? _cockpit.Read(AxisDeadZone) : default;
        bool available = _focused && (Source == ControlSource.Keyboard || Input.GetConnectedJoypads().Contains(DeviceId));
        if (!available)
            return _input.Read(0, 0, 0, false, false, false);
        if (Source == ControlSource.Keyboard)
            return _input.Read(Input.IsPhysicalKeyPressed(Key.W) ? 1 : 0, Input.IsPhysicalKeyPressed(Key.S) ? 1 : 0,
                (Input.IsPhysicalKeyPressed(Key.D) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.A) ? 1 : 0),
                Input.IsPhysicalKeyPressed(Key.Q), Input.IsPhysicalKeyPressed(Key.E));
        return _input.Read(Math.Clamp(Input.GetJoyAxis(DeviceId, JoyAxis.TriggerRight), 0, 1),
            Math.Clamp(Input.GetJoyAxis(DeviceId, JoyAxis.TriggerLeft), 0, 1),
            DrivingInput.CenteredAxis(Input.GetJoyAxis(DeviceId, JoyAxis.LeftX), AxisDeadZone),
            Input.IsJoyButtonPressed(DeviceId, JoyButton.LeftShoulder), Input.IsJoyButtonPressed(DeviceId, JoyButton.RightShoulder));
    }

    public override void _Process(double delta) => MotorSound.Update(_motor, State, _tuning, delta);

    public override void _PhysicsProcess(double delta)
    {
        AdvancePhysics(delta, ReadCommand());
    }

    public void AdvancePhysics(double delta, DrivingCommand command)
    {
        var previous = State with { X = _body.Position.X, Z = _body.Position.Z };
        GroundGrade? grade = null;
        Span<double> heights = _contact is null ? default : stackalloc double[TerrainContact.ProbeCount];
        if (_contact is not null)
        {
            if (!_contact.Sample(_body.Position, State.Heading, out var support, out var reason, heights))
            {
                if (BoundaryFeedback != reason) GD.Print($"Terrain support: {reason}; position={_body.Position}");
                BoundaryFeedback = reason;
                State = State with { Speed = 0 };
                _body.Velocity = Vector3.Zero;
                UpdateHud(command);
                return;
            }
            Support = support;
            grade = new GroundGrade(support.Grade);
        }
        var result = MovementModel.Step(previous, command, _tuning, delta, grade);
        var next = result.State;
        if (_contact is not null)
        {
            MoveOnTerrain(previous, next, delta, heights);
            double horizontal = new Vector2((float)(State.X - previous.X), (float)(State.Z - previous.Z)).Length();
            _groundPath += horizontal / Math.Cos((grade?.Degrees ?? 0) * Math.PI / 180);
        }
        else
        {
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
        }
        if (result.ShiftFeedback != null) Feedback(result.ShiftFeedback);
        _elapsed += delta;
        _feedbackSeconds = Math.Max(0, _feedbackSeconds - delta);
        if (!_coastal) RecordMeasurements(command, previous);
        UpdateHud(command);
    }

    private void MoveOnTerrain(MovementState previous, MovementState next, double delta, Span<double> heights)
    {
        bool wasObstacleContact = BoundaryFeedback.StartsWith("Obstacle contact");
        var target = new Vector3((float)next.X, _body.Position.Y, (float)next.Z);
        var yawSupport = Support;
        var support = Support;
        if (!_contact!.SweepFromSample(_body.Position, target, previous.Heading, next.Heading, heights, ref support, out var reason) ||
            (next.Heading != previous.Heading && target != _body.Position && !_contact.Sample(_body.Position, next.Heading, out yawSupport, out reason)))
        {
            if (BoundaryFeedback != reason) GD.Print($"Terrain boundary: {reason}; x={previous.X:F2}, z={previous.Z:F2}");
            BoundaryFeedback = reason;
            State = next with { X = previous.X, Z = previous.Z, Heading = previous.Heading, TurnRate = 0, Speed = 0 };
            _body.Velocity = Vector3.Zero;
            return;
        }
        BoundaryFeedback = "";
        // Upright feet use the highest footprint support. Lift and horizontal travel are
        // separate collision sweeps, never a height teleport through obstacles.
        float lift = Math.Max(0, (float)Math.Max(Math.Max(Support.Height, yawSupport.Height), support.Height) + 0.02f - _body.Position.Y);
        float liftedHeight = _body.Position.Y + lift;
        KinematicCollision3D? liftCollision = null;
        for (int attempt = 0; attempt < _body.MaxSlides && liftedHeight - _body.Position.Y > _body.SafeMargin; attempt++)
        {
            // A separating floor contact can consume the first sweep in shallow
            // overlap. Retry its remainder after recovery, without bypassing collision.
            var contact = _body.MoveAndCollide(Vector3.Up * (liftedHeight - _body.Position.Y));
            if (contact is null) break;
            if (contact.GetNormal().Y <= 0) { liftCollision = contact; break; }
        }
        bool liftBlocked = liftCollision is not null || _body.Position.Y < liftedHeight - _body.SafeMargin;
        var proposedRotation = new Vector3(0, -(float)next.Heading, 0);
        var shape = (BoxShape3D)_body.GetNode<CollisionShape3D>("HullCollision").Shape;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape, Transform = new Transform3D(Basis.FromEuler(proposedRotation * Mathf.Pi / 180),
                _body.Position + Vector3.Up * 10), Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() }, Margin = 0.001f
        };
        bool rotationBlocked = GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count != 0;
        if (!rotationBlocked) _body.RotationDegrees = proposedRotation;
        var travel = target - _body.Position;
        travel.Y = 0;
        var collision = !liftBlocked && !rotationBlocked ? _body.MoveAndCollide(travel) : null;
        _body.Velocity = Vector3.Down * (float)Math.Max(9.8 * delta, (_body.Position.Y - support.Height + 0.05) / delta);
        _body.MoveAndSlide();
        bool blocked = liftBlocked || collision is not null || rotationBlocked;
        State = next with { X = _body.Position.X, Z = _body.Position.Z,
            Heading = rotationBlocked ? previous.Heading : next.Heading, Speed = blocked ? 0 : next.Speed };
        if (blocked)
        {
            if (!wasObstacleContact)
                GD.Print($"Terrain obstacle contact: position={_body.Position}; heading={previous.Heading:F2}; lift={lift}; liftBlocked={liftBlocked}; liftNormal={liftCollision?.GetNormal()}; travelNormal={collision?.GetNormal()}; rotationBlocked={rotationBlocked}");
            BoundaryFeedback = "Obstacle contact; steer or reverse away";
        }
        if (State.X == target.X && State.Z == target.Z && State.Heading == next.Heading) Support = support;
        else if (_contact.Sample(_body.Position, State.Heading, out var actual, out var supportReason)) Support = actual;
        else
        {
            BoundaryFeedback = supportReason;
            GD.PushError($"Terrain support lost after collision movement: {supportReason}; position={_body.Position}");
            State = State with { Speed = 0 };
            _body.Velocity = Vector3.Zero;
        }
    }

    private void RecordMeasurements(DrivingCommand command, MovementState previous)
    {
        if (State.Gear != previous.Gear)
            GD.Print($"Movement observation: preset={(_presetB ? "B" : "A")}, source={Source}, shift={previous.Gear}->{State.Gear}, shift-speed={previous.Speed * 3.6:F3} km/h, t={_elapsed:F3} s");
        if (_accelerationStart == null && command.Accelerator > 0 && command.Brake == 0 && State.Gear > 0)
            _accelerationStart = _elapsed;
        double thirdLimit = _tuning.SpeedLimit(3);
        if (_accelerationStart != null && previous.Speed < thirdLimit && State.Speed >= thirdLimit)
        {
            GD.Print($"Movement observation: preset={(_presetB ? "B" : "A")}, source={Source}, target={thirdLimit * 3.6:F1} km/h, acceleration elapsed={_elapsed - _accelerationStart:F3} s");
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
        if (State.ChangingDirection) gear += State.Speed == 0 ? " (apply throttle)" : " (slowing to reverse direction)";
        string sourceName = Source == ControlSource.CockpitController ? "Cockpit controller" : Source.ToString();
        string device = Source == ControlSource.Keyboard ? "W/S pedals, A/D steering, Q/E shifts" :
            Source == ControlSource.CockpitController ? _cockpit.Status() :
            Input.GetConnectedJoypads().Contains(DeviceId) ? $"Device {DeviceId}: {Input.GetJoyName(DeviceId)}" : $"Device {DeviceId}: unavailable";
        _hud.Text = $"MOVEMENT EXPERIMENT | Preset {(_presetB ? "B" : "A")} (nominal {_tuning.Acceleration:F1} m/s²)\n" +
            $"Torque {_tuning.TorqueRating:F1}/20 | Mass {_tuning.Mass:F1} | Top {_tuning.SpeedLimit(5) * 3.6:F1} km/h\n" +
            $"Speed {State.Speed * 3.6:F1} km/h | Gear {gear} | Heading {State.Heading:F1}°\n" +
            $"{sourceName}: {device}\n" +
            $"Accelerator {command.Accelerator:F2} | Brake {command.Brake:F2} | Steering {command.Steering:F2}\n" +
            $"Lane x=30 m | Travel from marker 1: {-State.Z:F1} m | Marker 2: 200 m\n" +
            "F1 keyboard | F2 gamepad | F3 cockpit controller | F4 next device | P preset | R reset | T course\n" +
            $"Course {Course} | {Engine.GetFramesPerSecond():F0} FPS" + (_contact is null ? "\n" :
                $" | Height {Support.Height:F2} m | Grade {Support.Grade:F2} deg | Slope {Support.Slope:F2} deg\n" +
                $"Depth {Support.Depth:F2}/{WaterDepthLimit:F1} m | Climb limit {ClimbLimit:F1} deg | Contact {Grounded}\n" +
                $"Ground-path travel {_groundPath:F2} m (not longitudinal stopping distance)\n{BoundaryFeedback}\n") +
            (_focused ? "" : "FOCUS LOST: commands cleared\n") +
            (_feedbackSeconds > 0 ? _feedback : "Launch in 1; shift near each gear limit. Slightly early 5th still pulls. Bogged? Shift down.");
    }

    private void Feedback(string message, double seconds = 3)
    {
        _feedback = message;
        _feedbackSeconds = seconds;
    }
}
