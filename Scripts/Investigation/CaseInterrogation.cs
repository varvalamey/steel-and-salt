using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SteelAndSalt.Investigation;

public partial class CaseInterrogation : CanvasLayer
{
    [Export] private Label Claim { get; set; }
    [Export] private Label Prompt { get; set; }
    [Export] private ScrollContainer Scroll { get; set; }
    [Export] private FactPicker Facts { get; set; }
    [Export] private Label Exchange { get; set; }
    [Export] private Label Consequence { get; set; }
    [Export] private Label SelectionCount { get; set; }
    [Export] private Label SelectedFacts { get; set; }
    [Export] private Button Submit { get; set; }
    [Export] private Button Continue { get; set; }

    public event Action<CaseLie, bool> FactResolved;

    private CaseLie _lie;
    private IReadOnlyList<CaseFact> _facts;
    private int _argumentIndex;
    private bool? _correct;
    private bool _nextArgument;
    private bool _finalPhase;
    private bool _previousPause;
    private Input.MouseModeEnum _previousMouseMode;

    public override void _Ready()
    {
        Facts.SelectionChanged += UpdateSelection;
        Submit.Pressed += PresentFacts;
        Continue.Pressed += Advance;
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible || !input.IsActionPressed("ui_cancel"))
            return;

        GetViewport().SetInputAsHandled();
        Advance();
    }

    public void Present(CaseLie lie, IReadOnlyList<CaseFact> collectedFacts, bool finalPhase)
    {
        if (Visible)
            return;

        _lie = lie;
        _facts = collectedFacts;
        _argumentIndex = 0;
        _correct = null;
        _nextArgument = false;
        _finalPhase = finalPhase;
        Claim.Text = lie.Claim;
        Exchange.Text = Tr(lie.Opening);
        Exchange.Visible = !string.IsNullOrWhiteSpace(lie.Opening);
        Consequence.Hide();
        _previousPause = GetTree().Paused;
        _previousMouseMode = Input.MouseMode;
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Show();
        LoadArgument();
    }

    private void LoadArgument()
    {
        var argument = _lie.Arguments[_argumentIndex];
        Prompt.Text = Tr(argument.Prompt);
        Continue.Disabled = true;
        Continue.Text = "CASE_INTERROGATION_RESUME";
        Submit.Disabled = true;
        Consequence.Hide();
        var first = Facts.Populate(_facts, argument.RequiredFactIds.Length);
        UpdateSelection();
        Scroll.ScrollVertical = 0;
        if (first is not null)
            first.GrabFocus();
        else
        {
            _correct = false;
            Consequence.Text = "CASE_INTERROGATION_NO_EVIDENCE";
            Consequence.Show();
            Continue.Disabled = false;
            Continue.GrabFocus();
        }
    }

    private void UpdateSelection()
    {
        int count = Facts.Selected.Count;
        var argument = _lie.Arguments[_argumentIndex];
        SelectionCount.Text = string.Format(Tr("CASE_EVIDENCE_SELECTED"), count, argument.RequiredFactIds.Length);
        SelectedFacts.Text = count == 0 ? Tr("CASE_INTERROGATION_SELECT")
            : string.Join("\n", Facts.Selected.Select(fact => $"✓ {Tr(fact.Title)}"));
        Submit.Disabled = _correct.HasValue || _nextArgument ||
            count < argument.Minimum;
    }

    private void PresentFacts()
    {
        if (Submit.Disabled)
            return;

        var argument = _lie.Arguments[_argumentIndex];
        bool correct = argument.Accepts(Facts.Selected.Select(fact => fact.Id).ToArray());
        _nextArgument = correct && _argumentIndex + 1 < _lie.Arguments.Count;
        string response = correct
            ? (_nextArgument ? argument.AcceptedReply : _lie.Reply)
            : (string.IsNullOrWhiteSpace(_lie.Rejection) ? _lie.Claim : _lie.Rejection);
        string statement = string.Join(" ", Facts.Selected.Select(fact =>
            Tr(string.IsNullOrEmpty(fact.SpokenLine) ? fact.Title : fact.SpokenLine).ToString()));
        SelectedFacts.Text = string.Format(Tr("CASE_INTERROGATION_NORA"), statement);
        Exchange.Text = string.Format(Tr("CASE_INTERROGATION_REPLY"), Tr(response));

        if (!_nextArgument)
        {
            _correct = correct;
            if (correct && !string.IsNullOrEmpty(_lie.Echo))
                Exchange.Text += "\n\n" + string.Format(Tr("CASE_INTERROGATION_ECHO"), Tr(_lie.Echo));
            Consequence.Text = correct ? "CASE_INTERROGATION_RECORDED" : "CASE_INTERROGATION_WRONG";
            Consequence.Show();
        }

        Exchange.Show();
        Facts.Lock();
        Submit.Disabled = true;
        Continue.Text = _nextArgument ? "CASE_INTERROGATION_NEXT_ARGUMENT"
            : correct && _finalPhase ? "CASE_INTERROGATION_TO_VERDICT" : "CASE_INTERROGATION_RESUME";
        Continue.Disabled = false;
        Continue.GrabFocus();
    }

    private void Advance()
    {
        if (!Visible)
            return;

        if (_nextArgument)
        {
            _nextArgument = false;
            _argumentIndex++;
            LoadArgument();
            return;
        }
        if (_correct is not bool correct)
            return;

        Hide();
        GetTree().Paused = _previousPause;
        Input.MouseMode = _previousMouseMode;
        FactResolved?.Invoke(_lie, correct);
    }
}
