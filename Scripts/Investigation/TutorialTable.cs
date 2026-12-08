using Godot;
using SteelAndSalt.Journal;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class TutorialTable : Resource
{
    [Export] public Godot.Collections.Array<JournalEntry> Lessons { get; set; } = new();
}
