using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class VerdictSlot : Resource
{
    [Export] public string Prompt { get; set; } = "";
    [Export] public string CorrectFactId { get; set; } = "";
    [Export] public Godot.Collections.Dictionary<string, string> Options { get; set; } = new();
}
