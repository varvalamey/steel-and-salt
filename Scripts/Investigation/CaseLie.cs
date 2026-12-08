using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class CaseLie : Resource
{
    [Export(PropertyHint.MultilineText)] public string Claim { get; set; } = "";
    [Export] public Godot.Collections.Array<CaseArgument> Arguments { get; set; } = new();
    [Export(PropertyHint.MultilineText)] public string Opening { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Rejection { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Reply { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Echo { get; set; } = "";
    [Export] public Godot.Collections.Array<CaseFact> EchoFacts { get; set; } = new();
}
