using Godot;

namespace OpenVTBattalion.Bootstrap;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        GetNode<Label>("Interface/Status").Text =
            "OpenVTBattalion — foundation ready\n" +
            "Godot .NET + C#\n\n" +
            "Next: movement-feel experiment\n" +
            "Driving, controller mapping, and LAN are not implemented yet.";

        GD.Print("OpenVTBattalion: bootstrap ready.");
    }
}
