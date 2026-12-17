using System;
using Godot;
using OpenVTBattalion.Presentation;
using OpenVTBattalion.Simulation;
using TokisanGames;

namespace OpenVTBattalion.Validation;

public partial class TerrainDrivingCheck : Node3D
{
    private MovementExperiment _game = null!;
    private Terrain3D _synthetic = null!;
    private int _phase, _ticks, _passes;
    private MovementState _reference = new(X: 30);
    private readonly MovementTuning _tuning = new() { Acceleration = 1.5 };
    private double _initialHillHeight;
    private bool _waterBlocked, _obstacleChecked, _hillContactChecked;

    public override void _Ready()
    {
        GetTree().CreateTimer(135).Timeout += () => Fail("Terrain driving checks timed out");
        _game = ResourceLoader.Load<PackedScene>("res://scenes/worlds/MovementExperiment.tscn").Instantiate<MovementExperiment>();
        AddChild(_game);
        _game.SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            Tick(delta);
        }
        catch (Exception error)
        {
            Fail(error.ToString());
        }
    }

    private void Tick(double delta)
    {
        _ticks++;
        switch (_phase)
        {
            case 0:
            {
                var command = new DrivingCommand(1, 0, 0, _ticks == 1 ? 1 : 0);
                _reference = MovementModel.Step(_reference, command, _tuning, delta).State;
                _game.AdvancePhysics(delta, command);
                Require(Math.Abs(_game.State.Speed - _reference.Speed) < 0.00001 &&
                    Math.Abs(_game.State.Z - _reference.Z) < 0.002, "Flat scene default-B trajectory drift");
                if (_ticks < 180) return;
                Require(_game.Grounded && Math.Abs(_game.BodyPosition.Y) < 0.05, "Flat scene contact regression");
                Pass("flat scene contact and endpoint speed regression (180 ticks)");
                CheckMotorSound();
                _game.QueueFree();
                Next();
                return;
            }
            case 1:
                if (_ticks < 3) return;
                _game = ResourceLoader.Load<PackedScene>("res://scenes/worlds/TerrainDrivingExperiment.tscn").Instantiate<MovementExperiment>();
                AddChild(_game);
                _game.SetPhysicsProcess(false);
                Next();
                return;
            case 2:
                if (_ticks < 5) return;
                _game.AdvancePhysics(delta, new DrivingCommand(0, 0, 0));
                Require(_game.Grounded && Math.Abs(_game.BodyPosition.Y - 6) < 0.05, "Stored terrain spawn/contact failed");
                BoundaryChecks();
                Pass("stored dry spawn; native height/normal and boundary scenarios");
                _reference = new(X: 30);
                Next();
                return;
            case 3:
            {
                var command = new DrivingCommand(1, 0, 0, _ticks == 1 ? 1 : 0);
                _reference = MovementModel.Step(_reference, command, _tuning, delta).State;
                _game.AdvancePhysics(delta, command);
                Require(Math.Abs(_game.State.Speed - _reference.Speed) < 0.00001 &&
                    Math.Abs(_game.State.Z - _reference.Z) < 0.002 && _game.Grounded, "Terrain scene default-B trajectory drift");
                if (_ticks < 180) return;
                Pass("terrain flat lane retains numeric trajectory and contact (180 ticks)");
                var motor = _game.GetNode<AudioStreamPlayer>("MotorSound");
                Require(motor.Playing && motor.PitchScale > 1.5f, "Terrain motor did not follow first gear");
                Relocate(new(180, 6.02f, -60));
                Next();
                return;
            }
            case 4:
                if (_ticks < 5) return;
                _initialHillHeight = _game.BodyPosition.Y;
                Next();
                return;
            case 5:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0));
                Require(_game.BodyPosition.Y >= _game.Support.Height - 0.06, "Upright hull penetrates hill support");
                Require(_game.Grounded && _game.BoundaryFeedback == "", $"Hill contact failed: {_game.BoundaryFeedback}; body={_game.BodyPosition}; support={_game.Support}");
                if (_ticks < 1800) return;
                Require(_game.BodyPosition.Z < -125, "VT did not cross the flat-to-2-degree hill entry");
                Require(_game.BodyPosition.Y > _initialHillHeight + 0.05, "VT did not climb gentle hill");
                Pass("flat-to-2-degree hill entry follows footprint height without obstacle contact (1800 ticks)");
                _game.Reset();
                _game.SetPhysicsProcess(false);
                Require(_game.State == new MovementState(X: 30) && Math.Abs(_game.BodyPosition.Y - 6) < 0.05, "Dry reset failed");
                Pass("hill reset returns to dry flat Neutral with cleared velocity");
                Next();
                return;
            case 6:
                if (_ticks < 5) return;
                Next();
                return;
            case 7:
            {
                int gear = _game.State.Gear;
                int shift = gear == 0 || (gear < 5 && _game.State.Speed >= _tuning.SpeedLimit(gear) - 0.001) ? 1 : 0;
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0, shift));
                if (_ticks < 1400) return;
                Require(_game.State.Speed > 27.5, $"Maximum-speed collision check did not reach 100 km/h: {_game.State}; {_game.BoundaryFeedback}; body={_game.BodyPosition}");
                Relocate(new(30, 6.02f, -254));
                Next();
                return;
            }
            case 8:
                if (_ticks < 5) return;
                Next();
                return;
            case 9:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0));
                Require(_game.Grounded && Math.Abs(_game.BodyPosition.Y - 6) < 0.06 && _game.BoundaryFeedback == "",
                    "Dynamic collision failed at maximum speed across region seam");
                if (_ticks < 30) return;
                Require(_game.BodyPosition.Z < -260, "VT did not cross the region seam");
                Pass("100 km/h dynamic collision covers footprint across region seam");
                if (!_obstacleChecked)
                {
                    Relocate(new(0, 6.02f, -370));
                    _phase = 12;
                    _ticks = 0;
                    return;
                }
                if (!_hillContactChecked)
                {
                    _phase = 13;
                    _ticks = 0;
                    return;
                }
                Relocate(new(30, 0, -1640));
                Next();
                return;
            case 10:
                if (_ticks < 5) return;
                Next();
                return;
            case 11:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0));
                Require(_game.Support.Depth <= 2.001, $"Actual VT exceeded 2 m footprint depth: {_game.Support}");
                _waterBlocked |= _game.BoundaryFeedback.StartsWith("Deep water");
                if (_ticks < 120) return;
                Require(_waterBlocked && _game.BodyPosition.Z >= -1663.67f,
                    $"High-speed actual VT crossed water boundary: {_game.BodyPosition}; {_game.BoundaryFeedback}");
                Pass("actual high-speed VT stops before swept deep-water boundary");
                _game.Reset();
                Require(_game.State.Gear == 0 && _game.State.Speed == 0 && _game.Support.Depth == 0, "Water reset failed");
                Pass("water reset clears speed/gear and returns dry");
                _game.SetPhysicsProcess(false);
                Relocate(new(180, 0, -900));
                _phase = 20;
                _ticks = 0;
                return;
            case 20:
                if (_ticks < 5) return;
                Next();
                return;
            case 21:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0, _ticks == 1 ? 1 : 0));
                Require(_game.BoundaryFeedback == "" && _game.Grounded, "30-degree restart lost contact or blocked");
                if (_ticks < 300) return;
                Require(Math.Abs(_game.Support.Grade - 30) < 0.1 && _game.BodyPosition.Z < -902 &&
                    _game.State.Speed * 3.6 is > 2 and < 4, "Reference VT did not crawl up the 30-degree hill");
                Next();
                return;
            case 22:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0, _ticks == 1 ? 1 : 0));
                if (_ticks < 90) return;
                Require(_game.State.Gear == 2 && _game.State.Speed == 0 && _game.BoundaryFeedback == "",
                    "Second should stall without boundary feedback");
                Next();
                return;
            case 23:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0, _ticks == 1 ? -1 : 0));
                if (_ticks < 120) return;
                Require(_game.State.Gear == 1 && _game.State.Speed > 0.5 && _game.Grounded && _game.BoundaryFeedback == "",
                    "First did not recover after second stalled");
                Pass("30-degree first-gear restart, second-gear stall and downshift recovery");
                GD.Print($"Terrain driving checks PASS: {_passes} groups; automated only, no human/device approval.");
                SetPhysicsProcess(false);
                GetTree().Quit();
                return;
            case 12:
                if (_ticks < 5) return;
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 0));
                Require(_game.BodyPosition.Z >= -389.01f, "Maximum-speed VT penetrated the 16 m marker obstacle");
                if (_ticks < 90) return;
                Require(_game.BodyPosition.Z < -388.9f, "Obstacle check did not reach marker contact");
                Pass("100 km/h marker approach stops at swept hull contact without penetration");
                _obstacleChecked = true;
                _game.Reset();
                _game.SetPhysicsProcess(false);
                _phase = 7;
                _ticks = 0;
                return;
            case 13:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 1));
                if (_game.State.Heading < 2.22) return;
                Relocate(new(183.35388f, 0, -696.8969f));
                // Seed a 1 cm floor overlap, within the existing contact tolerance,
                // to exercise recovery rather than bypassing it with fixture clearance.
                _game.GetNode<CharacterBody3D>("VT").Position -= Vector3.Up * 0.03f;
                Next();
                return;
            case 14:
                if (_ticks < 5) return;
                Next();
                return;
            case 15:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, 1));
                Require(_game.BoundaryFeedback == "" && _game.Grounded,
                    $"Angled 29-degree hill contact failed: {_game.BoundaryFeedback}; body={_game.BodyPosition}; heading={_game.State.Heading}");
                Require(_game.BodyPosition.Y >= _game.Support.Height - 0.06, "Angled hill support penetration");
                if (_ticks < 100) return;
                Require(_game.BodyPosition.Z < -710, "Angled 29-degree hill traversal did not pass reported contact location");
                Pass("high-speed 29-degree hill entry with yaw retains contact and traversal");
                _hillContactChecked = true;
                _game.Reset();
                _game.SetPhysicsProcess(false);
                Next();
                return;
            case 16:
                _game.AdvancePhysics(delta, new DrivingCommand(0, 0, 1));
                if (_game.State.Heading < 32.5) return;
                Relocate(new(152.35158f, 0, -102.10162f));
                _game.GetNode<CharacterBody3D>("VT").Position -= Vector3.Up * 0.03f;
                Next();
                return;
            case 17:
                if (_ticks < 5) return;
                Next();
                return;
            case 18:
                _game.AdvancePhysics(delta, new DrivingCommand(1, 0, -1, _ticks == 1 ? -1 : 0));
                Require(_game.BoundaryFeedback == "" && _game.Grounded,
                    $"Angled 2-degree retreat failed: {_game.BoundaryFeedback}; body={_game.BodyPosition}");
                Require(_game.BodyPosition.Y >= _game.Support.Height - 0.06, "Retreat support penetration");
                if (_ticks < 180) return;
                Require(_game.BodyPosition.Z > -100 && _game.State.Heading < 30,
                    "Angled hill reverse travel or steering remained blocked");
                Pass("angled 2-degree floor recovery permits Reverse and steering");
                _game.Reset();
                _game.SetPhysicsProcess(false);
                var ceiling = new StaticBody3D { Name = "LiftCeiling", Position = new(30, 27.01f, 0) };
                ceiling.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(10, 2, 10) } });
                _game.AddChild(ceiling);
                Next();
                return;
            case 19:
                if (_ticks < 5) return;
                // Start below the ceiling, but in shallow floor overlap requiring recovery.
                _game.GetNode<CharacterBody3D>("VT").Position -= Vector3.Up * 0.03f;
                _game.AdvancePhysics(delta, new DrivingCommand(0, 0, 0));
                Require(_game.BoundaryFeedback.StartsWith("Obstacle contact"), "Ceiling failed to block terrain lift");
                Require(_game.BodyPosition.Y + 20 <= 26.011f, "Terrain recovery penetrated ceiling");
                Pass("real ceiling still blocks upward floor recovery without penetration");
                _game.GetNode<StaticBody3D>("LiftCeiling").QueueFree();
                _game.Reset();
                _game.SetPhysicsProcess(false);
                _phase = 7;
                _ticks = 0;
                return;
        }
    }

    private void CheckMotorSound()
    {
        var motor = _game.GetNode<AudioStreamPlayer>("MotorSound");
        Require(motor.Playing && motor.PitchScale > 1.5f, "Flat motor did not follow first gear");
        var loop = (AudioStreamWav)motor.Stream;
        byte[] pcm = loop.Data;
        Require(loop.LoopMode == AudioStreamWav.LoopModeEnum.Forward && loop.LoopBegin == 0 &&
            loop.LoopEnd > 0 && loop.LoopEnd * 2 <= pcm.Length && Array.Exists(pcm, b => b != 0), "Missing or silent motor loop");
        foreach (float pitch in new[] { 1f, 1.25f, 1.6f, 2f, 2.2f })
        {
            using var playback = loop.InstantiatePlayback();
            playback.Start((double)loop.LoopEnd / loop.MixRate - 0.02);
            int middle = (int)(0.02 * AudioServer.GetMixRate() / pitch);
            var mixed = playback.MixAudio(pitch, 2 * middle);
            Require(mixed.Length == 2 * middle, "Motor playback ended at the loop boundary");
            // Check for a sudden change in waveform slope across the mixed seam, not just in source PCM.
            for (int i = middle / 2; i < middle + middle / 2; i++)
            {
                float curvature = mixed[i + 1].X - 2 * mixed[i].X + mixed[i - 1].X;
                Require(Math.Abs(curvature) < 0.02f, $"Motor click at pitch {pitch}: {curvature}");
            }
            playback.Stop();
        }

        var tuning = _tuning with { Mass = 15 };
        (float Pitch, float Db) Settle(int gear, double speed)
        {
            MotorSound.Update(motor, new MovementState(Gear: gear, Speed: speed), tuning, 3);
            return (motor.PitchScale, motor.VolumeDb);
        }
        var idle = Settle(1, 0);
        var rated = Settle(1, tuning.SpeedLimit(1));
        MotorSound.Update(motor, new MovementState(Gear: 2, Speed: tuning.SpeedLimit(1)), tuning, 1.0 / 60);
        var shifting = motor.PitchScale;
        var second = Settle(2, tuning.SpeedLimit(1));
        Require(idle.Pitch < second.Pitch && second.Pitch < shifting && shifting < rated.Pitch &&
            idle.Db < second.Db && second.Db < rated.Db, "Upshift did not smoothly reduce pitch and gain");
        Require(Settle(-1, -tuning.SpeedLimit(-1)) == rated && Settle(0, 10) == idle,
            "Reverse or rolling Neutral motor response incorrect");
        var over = Settle(5, tuning.SpeedLimit(5) * 1.1);
        var extreme = Settle(5, tuning.SpeedLimit(5) * 4);
        Require(over.Pitch > rated.Pitch && extreme.Pitch > over.Pitch && extreme.Pitch <= rated.Pitch * 1.1f &&
            over.Db == rated.Db && extreme.Db == rated.Db, "Overspeed pitch or volume out of bounds");
        Pass("motor loop, effective limits, smooth upshift, Reverse, Neutral idle and capped overspeed");
    }

    private void BoundaryChecks()
    {
        _synthetic = Terrain3D.Instantiate();
        _synthetic.FreeEditorTextures = false;
        _synthetic.RegionSize = Terrain3D.RegionSizeEnum.Size64;
        _synthetic.CollisionMode = Terrain3DCollision.CollisionMode.Disabled;
        AddChild(_synthetic);
        _synthetic.SetCamera(_game.GetNode<Camera3D>("VT/NoseCamera"));
        for (int region = 0; region < 5; region++)
        {
            using var image = Image.CreateEmpty(64, 64, false, Image.Format.Rf);
            for (int z = 0; z < 64; z++)
            for (int x = 0; x < 64; x++)
            {
                double height = region < 3 ? (32 - z) * Math.Tan((44.9 + region * 0.1) * Math.PI / 180) :
                    region == 3 ? 2 - z * 0.25 : -2;
                image.SetPixel(x, z, new Color((float)height, 0, 0));
            }
            _synthetic.Data.ImportImages(new Godot.Collections.Array { image, default(Variant), default(Variant) }, new(region * 64, 0, 512));
        }
        var climb = new TerrainContact(_synthetic, _game.ClimbLimit, 2, -100);
        for (int i = 0; i < 3; i++)
        {
            var start = new Vector3(i * 64 + 32, 0, 544);
            bool allowed = climb.Sweep(start, start + Vector3.Forward, 0, 0, out _, out var reason);
            Require(allowed == (i < 2), $"Climb edge {44.9 + i * 0.1}: {reason}");
        }
        Require(climb.Sweep(new(160, 0, 544), new(160, 0, 546), 0, 0, out _, out _), "Over-steep downhill reverse is locked");
        Require(climb.Sweep(new(160, 0, 544), new(160, 0, 544), 0, -10, out _, out _), "Steering away from steep slope is locked");
        Pass("44.9/45/45.1 degree edges; over-steep downhill/steering escape");
        var water = new TerrainContact(_synthetic, _game.ClimbLimit, 2, 0);
        Require(water.Sweep(new(224, 0, 520), new(224, 0, 525), 0, 0, out _, out _), "Inclusive footprint depth 2 m rejected");
        Require(!water.Sweep(new(224, 0, 525), new(224, 0, 550), 0, 0, out _, out var deep) && deep.StartsWith("Deep water"), "Swept high-speed water entry allowed");
        Require(water.Sweep(new(224, 0, 530), new(224, 0, 528), 0, 0, out _, out _), "Edited over-depth position cannot retreat");
        Require(water.Sweep(new(288, 0, 540), new(288, 0, 541), 0, 0, out _, out _), "Uniform 2 m shallow water blocked");
        Pass("inclusive 2 m footprint depth, high-speed sweep and over-depth retreat");
        Require(!water.Sweep(new(288, 0, 540), new(340, 0, 540), 0, 0, out _, out _), "Missing region allowed");
        _synthetic.Data.SetControlHole(new(288, 0, 540), true);
        _synthetic.Data.UpdateMaps();
        Require(!water.Sample(new(288, 0, 540), 0, out _, out _), "Terrain hole treated as support");
        _synthetic.Data.SetControlHole(new(288, 0, 540), false);
        _synthetic.Data.SetHeight(new(288, 0, 540), double.NaN);
        _synthetic.Data.UpdateMaps();
        Require(!water.Sample(new(288, 0, 540), 0, out _, out _), "Nonfinite terrain treated as support");
        _synthetic.Data.SetHeight(new(288, 0, 540), 4);
        _synthetic.Data.UpdateMaps();
        Pass("missing region, hole and nonfinite support rejected");
        string directory = OS.GetEnvironment("OPENVT_TERRAIN_CHECK_OUTPUT");
        Require(!string.IsNullOrWhiteSpace(directory) && !DirAccess.DirExistsAbsolute(directory), "Use a new OPENVT_TERRAIN_CHECK_OUTPUT scratch directory");
        Require(DirAccess.MakeDirRecursiveAbsolute(directory) == Error.Ok, "Cannot create saved-edit check directory");
        _synthetic.Data.SaveDirectory(directory);
        var reloaded = Terrain3D.Instantiate();
        reloaded.FreeEditorTextures = false;
        reloaded.RegionSize = Terrain3D.RegionSizeEnum.Size64;
        reloaded.CollisionMode = Terrain3DCollision.CollisionMode.Disabled;
        reloaded.DataDirectory = directory;
        AddChild(reloaded);
        reloaded.SetCamera(_game.GetNode<Camera3D>("VT/NoseCamera"));
        Require(Math.Abs(reloaded.Data.GetHeight(new(288, 0, 540)) - 4) < 0.001, "Saved edit did not persist after reopening");
        reloaded.QueueFree();
        Pass("edited region saves and reloads independently (original course untouched)");
    }

    private void Relocate(Vector3 position)
    {
        var terrain = Terrain3D.Bind(_game.GetNode<Node3D>("Terrain"));
        var contact = new TerrainContact(terrain, _game.ClimbLimit, 2, 0);
        Require(contact.Sample(position, _game.State.Heading, out var support, out var reason), reason);
        var body = _game.GetNode<CharacterBody3D>("VT");
        body.Position = position with { Y = (float)support.Height + 0.02f };
        body.Velocity = Vector3.Zero;
    }

    private void Next() { _phase++; _ticks = 0; }
    private void Pass(string message) { _passes++; GD.Print($"Terrain check PASS: {message}"); }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private void Fail(string message)
    {
        GD.PushError($"Terrain driving check FAIL: phase={_phase}, tick={_ticks}: {message}");
        SetPhysicsProcess(false);
        GetTree().Quit(1);
    }
}
