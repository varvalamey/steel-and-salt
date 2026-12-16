using System.Collections.Generic;
using System.Linq;
using Godot;
using SteelAndSalt.Interaction;
using SteelAndSalt.Journal;

namespace SteelAndSalt.Investigation;

public partial class CaseLevel : Node
{
    internal enum Stage { Flat, Deductions, Circle, Duel, Interrogation, Verdict, Ending }
    internal static (Stage Stage, int Phase) NextStart { get; set; }
    private (Stage Stage, int Phase) _start;

    [Export] private CaseTable Table { get; set; }
    [Export] private TutorialTable Tutorial { get; set; }
    [Export] private Node3D ClueMarkers { get; set; }
    [Export] private Marker3D ArenaMarker { get; set; }
    [Export] private PackedScene ArenaScene { get; set; }
    [Export] private Node3D ArenaFurniture { get; set; }
    [Export] private Interactor Interactor { get; set; }
    [Export] private ClueHud ClueHud { get; set; }
    [Export] private JournalUI Notebook { get; set; }
    [Export] private CaseDeductions Deductions { get; set; }
    [Export] private CaseInterrogation Interrogation { get; set; }
    [Export] private CaseVerdict Verdict { get; set; }

    private readonly Dictionary<string, ClueTarget> _targets = new();
    private readonly HashSet<string> _updates = new();
    private readonly List<CaseFact> _observations = new();
    private JournalManager _journal;
    private Node3D _arena;
    private bool _summonScheduled;
    private bool _duelInProgress;

    public override void _Ready()
    {
        _journal = JournalManager.Instance;
        if (_journal is null || Table is null || string.IsNullOrWhiteSpace(Table.Id) ||
            ClueMarkers is null || ArenaMarker is null || ArenaScene is null ||
            Interactor is null || ClueHud is null || Verdict is null)
        {
            GD.PushError($"CaseLevel '{Name}': missing level table or scene references.");
            return;
        }

        CreateClueTargets();
        if (Interrogation is not null)
            Interrogation.FactResolved += ResolveFact;
        Verdict.SourceSealed += SealSource;
        if (Notebook is not null && Deductions is not null && Table.Deductions.Count > 0)
        {
            Notebook.ConfigureDeductions(OpenDeductions);
            Deductions.Deduced += RecordDeduction;
            Deductions.Closed += ReturnToNotebook;
        }
        else if (Table.Deductions.Count > 0)
            GD.PushError($"Case '{Table.Id}': deductions require both notebook and deductions UI.");
        if (Table.Lies.Count > 0 && Interrogation is null)
            GD.PushError($"Case '{Table.Id}': lies require interrogation UI.");
        if (Table.CluesToSummon < 1 || Table.CluesToSummon > _targets.Count)
            GD.PushError($"Case '{Table.Id}': summon threshold {Table.CluesToSummon} is invalid for {_targets.Count} clues.");

        AddNote("briefing", Table.BriefingTitle, Table.BriefingText, -100);
        AddNote("rumour", Table.RumourTitle, Table.RumourText, -90);
        foreach (var fact in Table.InitialFacts)
            AddFact(fact);
        if (!string.IsNullOrWhiteSpace(Table.EntryLine))
            ClueHud.ShowBriefMessage(Table.EntryLine);
        if (Tutorial is not null)
            foreach (var lesson in Tutorial.Lessons)
                _journal.Add(lesson);

        _journal.Reloaded += RefreshInvestigation;
        _start = NextStart;
        NextStart = default;
        if (_start.Stage != Stage.Flat)
            PrepareStage();
        RefreshInvestigation();
    }

    private void PrepareStage()
    {
        foreach (var clue in Table.Clues)
            AddFact(clue);
        if (_start.Stage == Stage.Deductions)
        {
            Callable.From(OpenDeductions).CallDeferred();
            return;
        }

        foreach (var deduction in Table.Deductions)
            AddFact(deduction);
        int completed = _start.Stage is Stage.Verdict or Stage.Ending ? Table.Lies.Count : _start.Phase;
        foreach (var lie in Table.Lies.Take(completed))
            foreach (var echo in lie.EchoFacts)
                AddFact(echo);
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_journal))
            _journal.Reloaded -= RefreshInvestigation;
        if (IsInstanceValid(Notebook))
            Notebook.ConfigureDeductions(null);
        if (IsInstanceValid(Deductions))
        {
            Deductions.Deduced -= RecordDeduction;
            Deductions.Closed -= ReturnToNotebook;
        }
        if (IsInstanceValid(Interrogation))
            Interrogation.FactResolved -= ResolveFact;
        if (IsInstanceValid(Verdict))
            Verdict.SourceSealed -= SealSource;
    }

    public override void _Process(double delta)
    {
        if (Interactor?.Actor is not Node3D actor)
            return;

        var focus = Interactor.CurrentPrompt is { Available: true } ? Interactor.CurrentTarget : null;
        foreach (var target in _targets.Values)
            target.UpdateHint(actor.GlobalPosition, target == focus, !_duelInProgress);
    }

    internal bool Inspect(LevelClue clue)
    {
        if (_duelInProgress || !_targets.TryGetValue(clue.Id, out var target) || !target.Enabled || target.Clue != clue ||
            !clue.RequiredClueIds.All(HasRecordedFact))
            return false;

        if (!HasRecordedFact(clue.Id))
        {
            if (!AddFact(clue))
                return false;
            RefreshInvestigation();
        }
        return true;
    }

    private void CreateClueTargets()
    {
        var markers = ClueMarkers.GetChildren().OfType<Marker3D>().ToDictionary(marker => marker.Name.ToString());
        foreach (var clue in Table.Clues)
        {
            if (clue is null || string.IsNullOrWhiteSpace(clue.Id) ||
                string.IsNullOrWhiteSpace(clue.Title) || string.IsNullOrWhiteSpace(clue.JournalText) ||
                _targets.ContainsKey(clue.Id))
            {
                GD.PushError($"Case '{Table.Id}': an incomplete or duplicate clue '{clue?.Id}'.");
                continue;
            }

            if (!markers.TryGetValue(clue.Id, out var marker))
            {
                GD.PushError($"Case '{Table.Id}': missing marker for clue '{clue.Id}'.");
                continue;
            }

            var target = new ClueTarget { Name = "Inspect" };
            target.Configure(this, clue, marker);
            marker.AddChild(target);
            _targets.Add(clue.Id, target);
        }
    }

    private void RefreshInvestigation()
    {
        _updates.Clear();
        var inspected = _targets.Values.Select(target => target.Clue)
            .Where(clue => HasRecordedFact(clue.Id)).ToArray();
        var resolved = new HashSet<ClueSynergy>();
        bool added;
        do
        {
            added = false;
            foreach (var clue in inspected)
                foreach (var update in clue.Synergies)
                {
                    if (update is null || resolved.Contains(update) ||
                        !update.RequiredClueIds.All(HasRecordedFact) ||
                        !update.RequiredUpdateIds.All(_updates.Contains))
                        continue;

                    resolved.Add(update);
                    if (!string.IsNullOrWhiteSpace(update.Id))
                        _updates.Add(update.Id);
                    added = true;
                }
        } while (added);

        _observations.Clear();
        foreach (var clue in inspected)
        {
            var update = clue.Synergies.LastOrDefault(resolved.Contains);
            var observation = update is null ? clue : new CaseFact
            {
                Id = clue.Id,
                Title = clue.Title,
                JournalText = update.JournalText,
                SpokenLine = update.SpokenLine,
            };
            _observations.Add(observation);
            _journal.UpdateDescription(FactKey(clue.Id), observation.JournalText);
        }

        foreach (var target in _targets.Values)
            target.SetDiscoveredArea((_arena is null || !target.HideWithArena) &&
                target.Clue.RequiredClueIds.All(HasRecordedFact));

        QueueSummonIfReady();
    }

    private string FactKey(string id) => $"{Table.Id}:clue:{id}";
    internal bool HasRecordedFact(string id) => _journal.Has(FactKey(id));
    private bool IsKnown(string id) => HasRecordedFact(id) || _updates.Contains(id);

    private bool AddFact(CaseFact fact) => _journal.Add(new JournalEntry
    {
        Id = FactKey(fact.Id),
        Section = fact is LevelClue ? JournalSection.Items : JournalSection.Notes,
        Title = fact.Title,
        Description = fact.JournalText,
    });

    private void AddNote(string id, string title, string description, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(title))
            return;
        _journal.Add(new JournalEntry
        {
            Id = $"{Table.Id}:{id}",
            Title = title,
            Description = description,
            SortOrder = sortOrder,
        });
    }

    private CaseFact[] CollectedFacts() => Table.InitialFacts
        .Concat(_observations)
        .Concat(Table.Deductions)
        .Concat(Table.Lies.SelectMany(lie => lie.EchoFacts))
        .Where(fact => IsKnown(fact.Id))
        .ToArray();

    private void OpenDeductions() => Deductions.Present(Table.Deductions, _observations, IsKnown);

    private void RecordDeduction(CaseDeduction deduction)
    {
        if (AddFact(deduction))
            QueueSummonIfReady();
    }

    private void ReturnToNotebook() => Notebook.Open(JournalSection.Items);

    private void QueueSummonIfReady()
    {
        if (_arena is not null || _summonScheduled || Table.CluesToSummon < 1)
            return;

        int inspected = _targets.Keys.Count(HasRecordedFact);
        if (inspected < Table.CluesToSummon)
        {
            ClueHud.ShowSummonHint(string.Format(Tr("CASE_CLUE_PROGRESS"), inspected, Table.CluesToSummon));
            return;
        }

        if (!Table.SummonRequiredFactIds.All(IsKnown))
        {
            if (!string.IsNullOrEmpty(Table.MissingFactsHint))
                ClueHud.ShowSummonHint(Table.MissingFactsHint);
            return;
        }

        _summonScheduled = true;
        CallDeferred(MethodName.SpawnArena);
    }

    private void SpawnArena()
    {
        _arena = ArenaScene.Instantiate<Node3D>();
        if (ArenaFurniture is not null)
        {
            ArenaFurniture.Hide();
            ArenaFurniture.ProcessMode = ProcessModeEnum.Disabled;
        }
        foreach (var target in _targets.Values.Where(target => target.HideWithArena))
            target.SetDiscoveredArea(false);

        _arena.Set("show_ghost_before_duel", false);
        _arena.Connect("transition_started", Callable.From(LockInvestigation));
        _arena.Connect("transition_failed", Callable.From(UnlockInvestigation));
        _arena.Connect("duel_started", Callable.From(OnDuelStarted));
        _arena.Connect("duel_finished", Callable.From<bool>(OnDuelFinished));
        if (Interrogation is not null && Table.Lies.Count > 0)
            _arena.Connect("interrogation_requested", Callable.From<int>(OnInterrogationRequested));
        ArenaMarker.AddChild(_arena);
        ClueHud.ShowSummonHint(Table.SummonHint);
        if (_start.Stage == Stage.Circle)
        {
            // Оставляем круг перед игроком, за пределами области автоматического вызова.
            Interactor.Actor.Call("teleport_to", ArenaMarker.ToGlobal(new Vector3(0.32f, 0.04f, 1.2f)));
        }
        else if (_start.Stage >= Stage.Duel)
        {
            var ghost = _arena.Get("ghost").AsGodotObject();
            ghost.Set("phase_index", _start.Stage >= Stage.Verdict ? Table.Lies.Count - 1 : _start.Phase);
            _arena.CallDeferred("start_duel", Interactor.Actor, false);
        }
    }

    private void OnDuelStarted()
    {
        LockInvestigation();
        UpdateLieAboveCircle();
        if (_start.Stage == Stage.Interrogation)
        {
            _start = default;
            _arena.Call("begin_interrogation");
        }
        else if (_start.Stage >= Stage.Verdict)
            _arena.Call("end_duel", true);
    }

    private void LockInvestigation()
    {
        _duelInProgress = true;
        Interactor.SetInteractionEnabled(false);
        ClueHud.Hide();
    }

    private void OnInterrogationRequested(int phaseIndex)
    {
        if (phaseIndex >= Table.Lies.Count || Table.Lies[phaseIndex].Arguments.Count == 0)
        {
            GD.PushError($"Case '{Table.Id}': no arguments for phase {phaseIndex + 1}.");
            _arena.Call("submit_fact", false);
            return;
        }

        Interrogation.Present(Table.Lies[phaseIndex], CollectedFacts(), phaseIndex + 1 == Table.Lies.Count);
    }

    private void ResolveFact(CaseLie lie, bool correct)
    {
        if (correct)
            foreach (var fact in lie.EchoFacts)
                AddFact(fact);

        _arena.Call("submit_fact", correct);
        if (_arena.Get("is_active").AsBool())
            UpdateLieAboveCircle();
    }

    private void UpdateLieAboveCircle()
    {
        var ghost = _arena.Get("ghost").AsGodotObject();
        int index = ghost.Get("phase_index").AsInt32();
        if (index < Table.Lies.Count)
            _arena.Call("set_lie", Tr(Table.Lies[index].Claim));
    }

    private void OnDuelFinished(bool won)
    {
        if (won)
        {
            var duelist = _arena.Get("duelist").AsGodotObject();
            var facts = CollectedFacts();
            if (Table.VerdictFactIds.Length > 0)
                facts = facts.Where(fact => Table.VerdictFactIds.Contains(fact.Id)).ToArray();
            Verdict.Present(Table, facts, duelist.Get("warmth").AsGodotObject() as Node);
            if (_start.Stage == Stage.Ending)
                Verdict.ShowTrueVerdict();
            return;
        }

        UnlockInvestigation();
    }

    private void UnlockInvestigation()
    {
        _duelInProgress = false;
        Interactor.SetInteractionEnabled(true);
        ClueHud.Show();
    }

    private void SealSource() => _arena.Call("seal_source");
}
