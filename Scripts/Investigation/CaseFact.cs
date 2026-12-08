using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class CaseFact : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public string Title { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string JournalText { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string SpokenLine { get; set; } = "";
}
