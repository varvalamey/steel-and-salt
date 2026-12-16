using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class CaseDeduction : CaseFact
{
    [Export] public string Question { get; set; } = "";
    [Export] public string[] RequiredFactIds { get; set; } = [];
    // Условия, которые должны быть выполнены, но не выбираются как карточки улик.
    [Export] public string[] PrerequisiteIds { get; set; } = [];
}
