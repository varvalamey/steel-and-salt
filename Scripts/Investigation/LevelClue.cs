using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class LevelClue : CaseFact
{
    [Export] public Mesh Mesh { get; set; }
    [Export] public PackedScene VisualScene { get; set; }
    [Export] public Vector3 HitboxSize { get; set; } = Vector3.Zero;
    [Export] public string ExaminedHint { get; set; } = "";
    [Export] public string[] RequiredClueIds { get; set; } = [];
    [Export] public Godot.Collections.Array<ClueSynergy> Synergies { get; set; } = new();
}
