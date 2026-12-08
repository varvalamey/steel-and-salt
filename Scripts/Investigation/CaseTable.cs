using Godot;

namespace SteelAndSalt.Investigation;

[GlobalClass]
public partial class CaseTable : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public Godot.Collections.Array<LevelClue> Clues { get; set; } = new();
    [Export] public Godot.Collections.Array<CaseFact> InitialFacts { get; set; } = new();
    [Export] public string EntryLine { get; set; } = "";
    [Export] public Godot.Collections.Array<CaseDeduction> Deductions { get; set; } = new();
    [Export(PropertyHint.Range, "1,100,1,or_greater")] public int CluesToSummon { get; set; } = 3;
    [Export] public string SummonHint { get; set; } = "CASE_SUMMON_READY";

    [ExportGroup("Interrogation")]
    /// <summary>По одной лжи на фазу призрака.</summary>
    [Export] public Godot.Collections.Array<CaseLie> Lies { get; set; } = new();
    [Export] public string MissingFactsHint { get; set; } = "";
    [Export] public string[] SummonRequiredFactIds { get; set; } = [];

    [ExportGroup("Briefing")]
    [Export] public string BriefingTitle { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string BriefingText { get; set; } = "";
    [Export] public string RumourTitle { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string RumourText { get; set; } = "";

    [ExportGroup("Verdict")]
    [Export] public string VerdictTitle { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string VerdictText { get; set; } = "";
    [Export] public Godot.Collections.Array<VerdictSlot> VerdictSlots { get; set; } = new();
    [Export] public string[] VerdictFactIds { get; set; } = [];
}
