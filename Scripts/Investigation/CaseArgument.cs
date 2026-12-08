using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class CaseArgument : Resource
{
    [Export] public string Prompt { get; set; } = "";
    [Export] public string[] RequiredFactIds { get; set; } = [];
    [Export] public int MinimumMatches { get; set; }
    [Export(PropertyHint.MultilineText)] public string AcceptedReply { get; set; } = "";

    public int Minimum => MinimumMatches > 0 ? MinimumMatches : RequiredFactIds.Length;

    public bool Accepts(IReadOnlyList<string> selected) =>
        selected.Count >= Minimum && selected.Count <= RequiredFactIds.Length &&
        selected.All(id => RequiredFactIds.Contains(id));
}
