using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SteelAndSalt.Investigation;

public partial class CaseVerdict : CanvasLayer
{
    private const string MainMenu = "res://Scenes/Prefabs/UI/Menus/MenuMain.tscn";

    [Export] private Label Header { get; set; }
    [Export] private Label WarmthLabel { get; set; }
    [Export] private Label Feedback { get; set; }
    [Export] private Label Statement { get; set; }
    [Export] private VBoxContainer Puzzle { get; set; }
    [Export] private VBoxContainer Slots { get; set; }
    [Export] private VBoxContainer Facts { get; set; }
    [Export] private Button Confirm { get; set; }
    [Export] private VBoxContainer Result { get; set; }
    [Export] private Label Title { get; set; }
    [Export] private RichTextLabel Body { get; set; }
    [Export] private Button MenuButton { get; set; }

    public event Action SourceSealed;

    private CaseTable _table;
    private Node _warmth;
    private Dictionary<string, CaseFact> _facts;
    private string[] _assigned;
    private string _selected;
    private VerdictDropButton[] _slotButtons;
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
        _facts = facts.ToDictionary(fact => fact.Id);
        _assigned = new string[table.VerdictSlots.Count];
        _slotButtons = new VerdictDropButton[_assigned.Length];
        _selected = null;
        _complete = false;
        Statement.Hide();
        Header.Text = "CASE_VERDICT_TAB";
        Feedback.Text = "CASE_VERDICT_INSTRUCTIONS";
        BuildSlots();
        BuildFactList(facts);
        Refresh();

        Result.Hide();
        Puzzle.Show();
        Show();
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (_assigned.Length == 0)
            ShowTrueVerdict();
        else if (Facts.GetChildCount() > 0)
            Facts.GetChild<Button>(0).GrabFocus();
    }

    private void BuildSlots()
    {
        Clear(Slots);
        for (int index = 0; index < _assigned.Length; index++)
        {
            int slot = index;
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = _table.VerdictSlots[index].Prompt });
            var button = new VerdictDropButton
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                AcceptsFact = _facts.ContainsKey,
                AssignFact = id => Assign(slot, id),
            };
            button.Pressed += () =>
            {
                if (_selected is not null)
                    Assign(slot, _selected);
            };
            row.AddChild(button);
            Slots.AddChild(row);
            _slotButtons[index] = button;
        }
    }

    private void BuildFactList(IReadOnlyList<CaseFact> facts)
    {
        Clear(Facts);
        var group = new ButtonGroup();
        foreach (var fact in facts)
        {
            var button = new FactDragButton
            {
                FactId = fact.Id,
                Text = fact.Title,
                TooltipText = fact.Title,
                ToggleMode = true,
                ButtonGroup = group,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            button.Pressed += () => _selected = fact.Id;
            Facts.AddChild(button);
        }
    }

    private void Assign(int index, string id)
    {
        _assigned[index] = id;
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _assigned.Length; i++)
        {
            var id = _assigned[i];
            _slotButtons[i].Text = id is null ? "CASE_VERDICT_EMPTY_SLOT" : _facts[id].Title;
            _slotButtons[i].TooltipText = _slotButtons[i].Text;
        }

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

        Statement.Text = string.Join(" ", _table.VerdictSlots.Select((slot, index) =>
            $"{Tr(slot.Prompt)} {Tr(_facts[_assigned[index]].Title)}."));
        Statement.Show();
        if (_table.VerdictSlots.Select(slot => slot.CorrectFactId).SequenceEqual(_assigned))
        {
            ShowTrueVerdict();
            return;
        }

        _warmth?.Call("take_hit", 1);
        if (IsInstanceValid(_warmth) && _warmth.Get("current").AsInt32() == 0)
        {
            Array.Clear(_assigned);
            _selected = null;
            foreach (Button button in Facts.GetChildren())
                button.SetPressedNoSignal(false);
            _warmth.Call("reset");
            Statement.Hide();
            Feedback.Text = "CASE_VERDICT_RESET";
        }
        else
            Feedback.Text = "CASE_VERDICT_WRONG";

        Refresh();
    }

    private void ShowTrueVerdict()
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

    private static void Clear(VBoxContainer container)
    {
        foreach (var child in container.GetChildren())
        {
            container.RemoveChild(child);
            child.QueueFree();
        }
    }
}
