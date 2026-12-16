using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SteelAndSalt.Journal;

namespace SteelAndSalt.Investigation;

public partial class CaseVerdict : CanvasLayer
{
    private const string MainMenu = "res://Scenes/Prefabs/UI/Menus/MenuMain.tscn";

    [Export] private Label Header { get; set; }
    [Export] private Label WarmthLabel { get; set; }
    [Export] private Label Feedback { get; set; }
    [Export] private VBoxContainer Puzzle { get; set; }
    [Export] private VBoxContainer Slots { get; set; }
    [Export] private Button Confirm { get; set; }
    [Export] private VBoxContainer Result { get; set; }
    [Export] private Label Title { get; set; }
    [Export] private RichTextLabel Body { get; set; }
    [Export] private Button MenuButton { get; set; }

    public event Action SourceSealed;

    private CaseTable _table;
    private Node _warmth;
    private IReadOnlyList<CaseFact> _availableFacts;
    private string[] _assigned;
    private Button _firstOption;
    private bool _complete;

    public override void _Ready()
    {
        Confirm.Pressed += CheckVerdict;
        MenuButton.Pressed += ReturnToMenu;
    }

    public void Present(CaseTable table, IReadOnlyList<CaseFact> facts, Node warmth)
    {
        _table = table;
        _warmth = warmth;
        _availableFacts = facts;
        _assigned = new string[table.VerdictSlots.Count];
        _complete = false;
        Header.Text = "CASE_VERDICT_TAB";
        Feedback.Text = "CASE_VERDICT_INSTRUCTIONS";
        BuildSlots();
        Refresh();

        Result.Hide();
        Puzzle.Show();
        Show();
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (_assigned.Length == 0)
            ShowTrueVerdict();
        else
            _firstOption?.GrabFocus();
    }

    private void BuildSlots()
    {
        foreach (var child in Slots.GetChildren())
        {
            Slots.RemoveChild(child);
            child.QueueFree();
        }
        _firstOption = null;

        for (int index = 0; index < _assigned.Length; index++)
        {
            int slotIndex = index;
            var slot = _table.VerdictSlots[index];
            var question = new VBoxContainer();
            var title = new Label { Text = slot.Prompt, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            title.AddThemeFontSizeOverride("font_size", 19);
            question.AddChild(title);

            var cards = new GridContainer { Columns = 3 };
            cards.AddThemeConstantOverride("h_separation", 8);
            cards.AddThemeConstantOverride("v_separation", 8);
            question.AddChild(cards);
            Slots.AddChild(question);

            IEnumerable<KeyValuePair<string, string>> options = slot.Options.Count > 0
                ? slot.Options : _availableFacts.Select(fact => KeyValuePair.Create(fact.Id, fact.Title));
            var group = new ButtonGroup();
            foreach (var (id, option) in options)
            {
                string text = Tr(option);
                var card = JournalCard.Create(text);
                card.ToggleMode = true;
                card.ButtonGroup = group;
                card.Toggled += pressed =>
                {
                    card.Text = pressed ? $"✓ {text}" : text;
                    if (pressed)
                    {
                        _assigned[slotIndex] = id;
                        Refresh();
                    }
                };
                cards.AddChild(card);
                _firstOption ??= card;
            }
        }
    }

    private void Refresh()
    {
        Confirm.Disabled = _assigned.Any(id => id is null);
        WarmthLabel.Visible = IsInstanceValid(_warmth);
        if (WarmthLabel.Visible)
            WarmthLabel.Text = string.Format(Tr("CASE_VERDICT_WARMTH"),
                _warmth.Get("current").AsInt32(), _warmth.Get("max_warmth").AsInt32());
    }

    private void CheckVerdict()
    {
        if (_complete || Confirm.Disabled)
            return;

        if (_table.VerdictSlots.Select(slot => slot.CorrectFactId).SequenceEqual(_assigned))
        {
            ShowTrueVerdict();
            return;
        }

        _warmth?.Call("take_hit", 1);
        if (IsInstanceValid(_warmth) && _warmth.Get("current").AsInt32() == 0)
        {
            Array.Clear(_assigned);
            BuildSlots();
            _firstOption?.GrabFocus();
            _warmth.Call("reset");
            Feedback.Text = "CASE_VERDICT_RESET";
        }
        else
            Feedback.Text = "CASE_VERDICT_WRONG";

        Refresh();
    }

    internal void ShowTrueVerdict()
    {
        _complete = true;
        SourceSealed?.Invoke();
        Header.Text = "CASE_VERDICT_COMPLETE";
        Title.Text = _table.VerdictTitle;
        Body.Text = Tr(_table.VerdictText);
        Puzzle.Hide();
        Result.Show();
        MenuButton.GrabFocus();
    }

    private void ReturnToMenu()
    {
        var tree = GetTree();
        var error = tree.ChangeSceneToFile(MainMenu);
        if (error == Error.Ok)
            tree.Paused = false;
        else
            GD.PushError($"Could not open the main menu: {error}");
    }
}
