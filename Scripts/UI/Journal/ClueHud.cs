using Godot;
using SteelAndSalt.Interaction;
using SteelAndSalt.Investigation;

namespace SteelAndSalt.Journal;

public partial class ClueHud : CanvasLayer
{
    [Export] private Interactor ClueInteractor { get; set; }
    [Export] private StringName JournalAction { get; set; } = "journal_toggle";
    [Export] private Control CloseupPage { get; set; }
    [Export] private Camera3D CloseupCamera { get; set; }
    [Export] private Label CloseupTitle { get; set; }
    [Export] private Label CloseupText { get; set; }
    [Export] private Label CloseupHint { get; set; }
    [Export] private Button CloseupBack { get; set; }

    private JournalManager _journal;
    private Label _prompt;
    private Label _clueTitle;
    private Label _journalNotice;
    private Label _summonHint;
    private Control _aimDot;
    private Timer _titleTimer;
    private Timer _noticeTimer;
    private Camera3D _roomCamera;
    private ClueTarget _temporarilyVisibleClue;
    private Input.MouseModeEnum _previousMouseMode;

    public override void _Ready()
    {
        _prompt = GetNode<Label>("InspectPrompt");
        _clueTitle = GetNode<Label>("ClueTitle");
        _journalNotice = GetNode<Label>("Status/JournalNotice");
        _summonHint = GetNode<Label>("Status/SummonHint");
        _aimDot = GetNode<Control>("AimDot");
        _titleTimer = GetNode<Timer>("TitleTimer");
        _noticeTimer = GetNode<Timer>("NoticeTimer");
        _titleTimer.Timeout += _clueTitle.Hide;
        _noticeTimer.Timeout += _journalNotice.Hide;
        ClueInteractor.PromptChanged += UpdatePrompt;
        ClueInteractor.InteractionPerformed += ShowClueTitle;
        if (CloseupBack is not null)
            CloseupBack.Pressed += CloseCloseup;
        CloseupCamera?.SetCullMaskValue(ClueTarget.HintLayer, false);

        _journal = JournalManager.Instance;
        if (_journal is not null)
        {
            _journal.EntryAdded += OnJournalEntryChanged;
            _journal.EntryUpdated += OnJournalEntryChanged;
        }
    }

    public override void _Input(InputEvent input)
    {
        if (CloseupPage?.Visible != true ||
            !(input.IsActionPressed("ui_cancel") || input.IsActionPressed(ClueInteractor.InteractAction)))
            return;

        GetViewport().SetInputAsHandled();
        CloseCloseup();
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
        {
            string text = prompt.Value.Data.PromptText;
            if (ClueInteractor.CurrentTarget is ClueTarget clue)
                text = $"{text} · {Tr(clue.Clue.Title)}";
            _prompt.Text = WithShortcut(ClueInteractor.InteractAction, text);
        }
    }

    private void ShowClueTitle(Node target, int result)
    {
        if (result != (int)InteractionResult.Success || target is not ClueTarget clue)
            return;

        if (CloseupCamera is not null && CloseupPage is not null && clue.CloseupOffset != Vector3.Zero)
            OpenCloseup(clue);
        else
            ShowBriefMessage(string.IsNullOrWhiteSpace(clue.Clue.ExaminedHint) ? clue.Clue.Title : clue.Clue.ExaminedHint);
    }

    private void OpenCloseup(ClueTarget clue)
    {
        _roomCamera = GetViewport().GetCamera3D();
        _previousMouseMode = Input.MouseMode;
        if (!clue.Visible)
        {
            _temporarilyVisibleClue = clue;
            clue.Show();
        }
        CloseupCamera.GlobalPosition = clue.GlobalPosition + clue.CloseupOffset;
        CloseupCamera.LookAt(clue.GlobalPosition + clue.CloseupFocus);
        CloseupCamera.MakeCurrent();
        CloseupTitle.Text = clue.Clue.Title;
        CloseupText.Text = clue.Clue.JournalText;
        CloseupHint.Text = clue.Clue.ExaminedHint;
        CloseupHint.Visible = !string.IsNullOrWhiteSpace(clue.Clue.ExaminedHint);
        CloseupBack.Text = WithShortcut(ClueInteractor.InteractAction, Tr("CASE_CLOSEUP_BACK"));
        _prompt.Hide();
        _aimDot.Hide();
        _clueTitle.Hide();
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        CloseupPage.Show();
        CloseupBack.GrabFocus();
    }

    private void CloseCloseup()
    {
        CloseupPage.Hide();
        _temporarilyVisibleClue?.Hide();
        _temporarilyVisibleClue = null;
        if (IsInstanceValid(_roomCamera))
            _roomCamera.MakeCurrent();
        _aimDot.Show();
        GetTree().Paused = false;
        Input.MouseMode = _previousMouseMode;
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
