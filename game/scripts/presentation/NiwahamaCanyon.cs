using Godot;
using static System.MathF;

namespace OpenVTBattalion.Presentation;

public partial class NiwahamaCanyon : Node3D
{
    public static readonly Vector3 Spawn = new(0, 6, 1080);
    private const int Step = 8;
    private const int Extent = 1760;
    private const int Width = 2 * Extent / Step + 1;

    private static float Shore(float x) => 1184 + 0.00012f * x * x + 25 * Sin(x / 154) + 10 * Sin(x / 58);

    private static float Road(float x, float z)
    {
        // Distance to the rounded circuit and the straight beach approach through its centre.
        float dx = Abs(x) - 480, dz = Abs(z) - 400;
        float loop = new Vector2(Max(dx, 0), Max(dz, 0)).Length() + Min(Max(dx, dz), 0) - 400;
        return Min(Abs(loop), new Vector2(x, z - Mathf.Clamp(z, -800, 1096)).Length());
    }

    private static float Height(float x, float z, float road, float inland, FastNoiseLite noise)
    {
        float n = noise.GetNoise2D(x, z);
        float dunes = 5 + 3 * Sin(x / 60 + z / 37) + 2 * Cos(z / 23 - x / 82);
        float hills = 15 + 8 * Sin(x / 115 + z / 98) + 6 * Cos(z / 70) + 4 * n;
        float relief = Mathf.Lerp(dunes, hills, Mathf.SmoothStep(320, 900, inland));
        float ground = 6 + relief * Mathf.SmoothStep(32, 176, road) * Mathf.SmoothStep(90, 280, inland);
        float rim = Max(Abs(x) - 1160, -z - 1024);
        float mountains = Mathf.SmoothStep(0, 520, rim) * (388 + 195 * n + 78 * Sin((x + z) / 137));
        return Min(ground, inland * 0.08f) + mountains;
    }

    public override void _Ready()
    {
        var noise = new FastNoiseLite { Seed = 314, Frequency = 0.004f, FractalOctaves = 5 };
        var vertices = new Vector3[Width * Width];
        var uv = new Vector2[vertices.Length];
        var indices = new int[6 * (Width - 1) * (Width - 1)];
        int k = 0;
        for (int row = 0; row < Width; row++)
        for (int col = 0; col < Width; col++)
        {
            int i = row * Width + col;
            float x = col * Step - Extent, z = row * Step - Extent;
            float road = Road(x, z), inland = Shore(x) - z;
            vertices[i] = new(x, Height(x, z, road, inland, noise), z);
            uv[i] = new(road, inland);
            if (row == Width - 1 || col == Width - 1) continue;
            indices[k++] = i;
            indices[k++] = i + 1;
            indices[k++] = i + Width;
            indices[k++] = i + Width;
            indices[k++] = i + 1;
            indices[k++] = i + Width + 1;
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var surface = new SurfaceTool();
        surface.CreateFrom(mesh, 0);
        surface.GenerateNormals();
        mesh = surface.Commit();
        var land = new StaticBody3D { Name = "Basin" };
        AddChild(land);
        land.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = Material("Ground") });
        land.AddChild(new CollisionShape3D { Name = "Terrain", Shape = mesh.CreateTrimeshShape() });

        Barrier(land, new(-1410, -1280), new(-1410, 1700));
        Barrier(land, new(1410, -1280), new(1410, 1700));
        Barrier(land, new(-1410, -1280), new(1410, -1280));
        for (int x = -1440; x < 1440; x += 32)
            Barrier(land, new(x, Shore(x)), new(x + 32, Shore(x + 32)));

        AddChild(new MeshInstance3D
        {
            Name = "Sea", Position = new(0, 0, 3000), Mesh = new PlaneMesh { Size = new(12000, 4000) },
            MaterialOverride = Material("Sea")
        });
    }

    private static ShaderMaterial Material(string name) => new()
    {
        Shader = GD.Load<Shader>($"res://scenes/worlds/Niwahama{name}.gdshader")
    };

    private static void Barrier(StaticBody3D land, Vector2 a, Vector2 b)
    {
        var centre = (a + b) / 2;
        land.AddChild(new CollisionShape3D
        {
            Position = new(centre.X, 250, centre.Y), Rotation = new(0, -(b - a).Angle(), 0),
            Shape = new BoxShape3D { Size = new(a.DistanceTo(b) + 4, 600, 6) }
        });
    }
}
