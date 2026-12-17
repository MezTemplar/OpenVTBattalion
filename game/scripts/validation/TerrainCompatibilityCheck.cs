using System;
using Godot;
using TokisanGames;

namespace OpenVTBattalion.Validation;

public partial class TerrainCompatibilityCheck : Node3D
{
    private Terrain3D _terrain = null!;
    private CharacterBody3D _body = null!;
    private int _ticks;

    public override void _Ready()
    {
        GetTree().CreateTimer(10).Timeout += () => Fail("Terrain compatibility check timed out.");
        _terrain = Terrain3D.Instantiate();
        _terrain.FreeEditorTextures = false;
        _terrain.RegionSize = Terrain3D.RegionSizeEnum.Size64;
        _terrain.CollisionMode = Terrain3DCollision.CollisionMode.FullGame;
        AddChild(_terrain);
        GD.Print($"Terrain gate: native version={_terrain.Version}");
        if (_terrain.Version != "1.1.0")
        {
            Fail("Expected the pinned Terrain3D 1.1.0 native library.");
            return;
        }
        using var height = Image.CreateEmpty(64, 64, false, Image.Format.Rf);
        height.Fill(new Color(3, 0, 0));
        _terrain.Data.ImportImages(new Godot.Collections.Array { height, default(Variant), default(Variant) });
        if (Math.Abs(_terrain.Data.GetHeight(new Vector3(32, 0, 32)) - 3) > 0.01)
        {
            Fail("Typed C# terrain height access failed.");
            return;
        }
        _body = new CharacterBody3D { Position = new Vector3(32, 12, 32) };
        _body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * 2 } });
        _body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One * 2 } });
        AddChild(_body);
        var camera = new Camera3D { Position = new Vector3(55, 35, 55), Current = true };
        AddChild(camera);
        camera.LookAt(new Vector3(32, 3, 32));
        _terrain.SetCamera(camera);
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-60, -30, 0) });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_body is null) return;
        _body.Velocity = new Vector3(0, _body.Velocity.Y - (float)(9.8 * delta), 0);
        _body.MoveAndSlide();
        if (++_ticks != 180) return;
        if (!_body.IsOnFloor() || Math.Abs(_body.Position.Y - 4) > 0.05)
        {
            Fail($"Terrain collision failed: floor={_body.IsOnFloor()}, y={_body.Position.Y}");
            return;
        }
        GD.Print("Terrain gate: typed C# height and CharacterBody3D collision PASS");
        if (DisplayServer.GetName() == "headless")
        {
            GD.Print("Terrain gate: rendering NOT CHECKED (headless)");
            GetTree().Quit();
            return;
        }
        SetPhysicsProcess(false);
        Callable.From(CaptureFrame).CallDeferred();
    }

    private async void CaptureFrame()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var path = OS.GetEnvironment("OPENVT_TERRAIN_SCREENSHOT");
        if (string.IsNullOrWhiteSpace(path))
        {
            Fail("Set OPENVT_TERRAIN_SCREENSHOT to an absolute PNG path for rendering evidence.");
            return;
        }
        using var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(path);
        if (error != Error.Ok)
        {
            Fail($"Could not save render evidence: {error}");
            return;
        }
        GD.Print($"Terrain gate: render frame saved to {path}; inspect it before accepting rendering.");
        GetTree().Quit();
    }

    private void Fail(string message)
    {
        GD.PushError(message);
        SetPhysicsProcess(false);
        GetTree().Quit(1);
    }
}
