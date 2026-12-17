using System;
using Godot;
using TokisanGames;

namespace OpenVTBattalion.Validation;

public partial class PrepareTerrainCourse : Node3D
{
    public const string CourseDirectory = "res://assets/original/terrain-driving";
    public static readonly double[] HillGrades = { 2, 5, 10, 29, 30, 31 };

    public static float HeightAt(double x, double z)
    {
        double height = 6 - Math.Clamp((-z - 1400) / 400, 0, 1) * 12;
        double width = Math.Clamp(Math.Min(x - 110, 250 - x) / 30, 0, 1);
        width = width * width * (3 - 2 * width);
        for (int i = 0; i < HillGrades.Length; i++)
        {
            double along = -z - (80 + 200 * i);
            double ramp = Math.Clamp(Math.Min(along, 140 - along), 0, 50);
            height += width * ramp * Math.Tan(HillGrades[i] * Math.PI / 180);
        }
        return (float)height;
    }

    public override void _Ready()
    {
        string directory = OS.GetEnvironment("OPENVT_TERRAIN_OUTPUT");
        if (string.IsNullOrWhiteSpace(directory)) directory = CourseDirectory;
        if (DirAccess.DirExistsAbsolute(directory))
        {
            GD.PushError($"Refusing to overwrite existing terrain: {directory}. Choose a new OPENVT_TERRAIN_OUTPUT directory.");
            GetTree().Quit(1);
            return;
        }
        var error = DirAccess.MakeDirRecursiveAbsolute(directory);
        if (error != Error.Ok) throw new InvalidOperationException($"Cannot create terrain directory: {error}");
        var terrain = Terrain3D.Instantiate();
        terrain.FreeEditorTextures = false;
        terrain.RegionSize = Terrain3D.RegionSizeEnum.Size256;
        terrain.CollisionMode = Terrain3DCollision.CollisionMode.Disabled;
        var camera = new Camera3D { Current = true };
        AddChild(camera);
        AddChild(terrain);
        terrain.SetCamera(camera);
        for (int rz = -8; rz <= 0; rz++)
        for (int rx = -1; rx <= 1; rx++)
        {
            var heights = new byte[256 * 256 * sizeof(float)];
            using var colors = Image.CreateEmpty(256, 256, false, Image.Format.Rgba8);
            for (int z = 0; z < 256; z++)
            for (int x = 0; x < 256; x++)
            {
                float height = HeightAt(rx * 256 + x, rz * 256 + z);
                BitConverter.TryWriteBytes(heights.AsSpan((z * 256 + x) * sizeof(float)), height);
                colors.SetPixel(x, z, height < 2 ? new Color(0.68f, 0.60f, 0.40f) : new Color(0.24f, 0.38f, 0.22f));
            }
            using var image = Image.CreateFromData(256, 256, false, Image.Format.Rf, heights);
            terrain.Data.ImportImages(new Godot.Collections.Array { image, default(Variant), colors }, new Vector3(rx * 256, 0, rz * 256));
        }
        terrain.Data.SaveDirectory(directory);
        using var saved = DirAccess.Open(directory);
        if (saved is null || saved.GetFiles().Length != 27)
            throw new InvalidOperationException("Expected 27 saved original Terrain3D regions.");
        GD.Print($"Terrain preparation PASS: 27 original regions saved to {directory}; launch never regenerates them.");
        GetTree().Quit();
    }
}
