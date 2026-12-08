using Godot;
using SteelAndSalt.Interaction;
using SteelAndSalt.Investigation;

namespace SteelAndSalt.Journal;

public partial class ClueHud : CanvasLayer
{
    [Export] private Interactor ClueInteractor { get; set; }
    [Export] private StringName JournalAction { get; set; } = "journal_toggle";

    private JournalManager _journal;
    private Label _prompt;
    private Label _clueTitle;
    private Label _journalNotice;
    private Label _summonHint;
    private Timer _titleTimer;
    private Timer _noticeTimer;

    public override void _Ready()
    {
        _prompt = GetNode<Label>("InspectPrompt");
        _clueTitle = GetNode<Label>("ClueTitle");
        _journalNotice = GetNode<Label>("Status/JournalNotice");
        _summonHint = GetNode<Label>("Status/SummonHint");
        _titleTimer = GetNode<Timer>("TitleTimer");
        _noticeTimer = GetNode<Timer>("NoticeTimer");
        _titleTimer.Timeout += _clueTitle.Hide;
        _noticeTimer.Timeout += _journalNotice.Hide;
        ClueInteractor.PromptChanged += UpdatePrompt;
        ClueInteractor.InteractionPerformed += ShowClueTitle;

        _journal = JournalManager.Instance;
        if (_journal is not null)
        {
            _journal.EntryAdded += OnJournalEntryChanged;
            _journal.EntryUpdated += OnJournalEntryChanged;
        }
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(ClueInteractor))
        {
            ClueInteractor.PromptChanged -= UpdatePrompt;
            ClueInteractor.InteractionPerformed -= ShowClueTitle;
        }
        if (IsInstanceValid(_journal))
        {
            _journal.EntryAdded -= OnJournalEntryChanged;
            _journal.EntryUpdated -= OnJournalEntryChanged;
        }
    }

    public void ShowSummonHint(string title)
    {
        _summonHint.Text = title;
        _summonHint.Show();
    }

    private void UpdatePrompt(InteractionPrompt? prompt)
    {
        _prompt.Visible = prompt is { Available: true };
        if (_prompt.Visible)
            _prompt.Text = WithShortcut(ClueInteractor.InteractAction, prompt.Value.Data.PromptText);
    }

    private void ShowClueTitle(Node target, int result)
    {
        if (result != (int)InteractionResult.Success || target is not ClueTarget clue)
            return;

        ShowBriefMessage(clue.Clue.Title);
    }

    public void ShowBriefMessage(string text)
    {
        _clueTitle.Text = text;
        _clueTitle.Show();
        _titleTimer.Start();
    }

    private void OnJournalEntryChanged(JournalEntry entry)
    {
        _journalNotice.Text = WithShortcut(JournalAction, Tr("CASE_JOURNAL_UPDATED"));
        _journalNotice.Show();
        _noticeTimer.Start();
    }

    private static string WithShortcut(StringName action, string text)
    {
        var bindings = InputMap.ActionGetEvents(action);
        if (bindings.Count == 0)
            return text;

        var eventText = bindings[0] is InputEventKey key && key.PhysicalKeycode != Key.None &&
            !key.CtrlPressed && !key.ShiftPressed && !key.AltPressed && !key.MetaPressed
                ? OS.GetKeycodeString(key.PhysicalKeycode)
                : bindings[0].AsText();
        return $"[{eventText}] {text}";
    }
}
