using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class ClueSynergy : CaseFact
{
    [Export] public string[] RequiredClueIds { get; set; } = [];
    [Export] public string[] RequiredUpdateIds { get; set; } = [];
}
