using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SteelAndSalt.Journal;

namespace SteelAndSalt.Investigation;

public partial class CaseDeductions : CanvasLayer
{
    [Export] private VBoxContainer Topics { get; set; }
    [Export] private FactPicker Facts { get; set; }
    [Export] private Label Feedback { get; set; }
    [Export] private Label Progress { get; set; }
    [Export] private ScrollContainer Scroll { get; set; }
    [Export] private Label DetailTitle { get; set; }
    [Export] private RichTextLabel DetailText { get; set; }
    [Export] private Button Confirm { get; set; }
    [Export] private Button Back { get; set; }

    public event Action<CaseDeduction> Deduced;
    public event Action Closed;

    private CaseDeduction _deduction;
    private readonly Dictionary<CaseDeduction, Button> _topicButtons = new();
    private IReadOnlyList<CaseFact> _facts;
    private Predicate<string> _isKnown;
    private bool _previousPause;
    private Input.MouseModeEnum _previousMouseMode;

    public override void _Ready()
    {
        Facts.SelectionChanged += UpdateConfirm;
        Facts.FactViewed += ShowFact;
        Confirm.Pressed += ConfirmSelection;
        Back.Pressed += Close;
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible || !input.IsActionPressed("ui_cancel"))
            return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    public void Present(IEnumerable<CaseDeduction> deductions, IReadOnlyList<CaseFact> facts, Predicate<string> isKnown)
    {
        _facts = facts;
        _isKnown = isKnown;
        _deduction = null;
        Facts.Populate(Array.Empty<CaseFact>(), 0);
        Feedback.Text = "CASE_DEDUCTION_SELECT";
        ShowFact(null);
        Confirm.Disabled = true;
        foreach (var child in Topics.GetChildren())
        {
            Topics.RemoveChild(child);
            child.QueueFree();
        }

        Button first = null;
        CaseDeduction firstDeduction = null;
        _topicButtons.Clear();
        var group = new ButtonGroup();
        foreach (var deduction in deductions)
        {
            var button = JournalCard.Create(Tr(deduction.Question));
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.Pressed += () => Select(deduction);
            Topics.AddChild(button);
            _topicButtons.Add(deduction, button);
            first ??= button;
            firstDeduction ??= deduction;
        }
        RefreshProgress();

        _previousPause = GetTree().Paused;
        _previousMouseMode = Input.MouseMode;
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Show();
        if (first is not null)
        {
            first.SetPressedNoSignal(true);
            Select(firstDeduction);
        }
        (first ?? Back).GrabFocus();
    }

    private void Select(CaseDeduction deduction)
    {
        _deduction = deduction;
        bool known = _isKnown(deduction.Id);
        int required = deduction.RequiredFactIds.Length;
        Facts.Populate(known ? Array.Empty<CaseFact>() : _facts, required);
        Scroll.ScrollVertical = 0;
        if (known)
        {
            var sources = _facts.Where(fact => deduction.RequiredFactIds.Contains(fact.Id))
                .Select(fact => Tr(fact.Title).ToString());
            ShowFact(deduction);
            DetailText.Text += $"\n\n{string.Format(Tr("CASE_DEDUCTION_SOURCES"), string.Join(" · ", sources))}";
            Feedback.Text = "CASE_DEDUCTION_RECORDED";
        }
        else
        {
            ShowFact(null);
            Feedback.Text = string.Format(Tr("CASE_DEDUCTION_COUNT"), required);
        }
        UpdateConfirm();
    }

    private void ShowFact(CaseFact fact)
    {
        DetailTitle.Text = fact is null ? "CASE_DEDUCTION_OBSERVATION" : Tr(fact.Title);
        DetailText.Text = fact is null ? Tr("CASE_DEDUCTION_READ") : Tr(fact.JournalText);
        DetailText.ScrollToLine(0);
    }

    private void UpdateConfirm() => Confirm.Disabled = _deduction is null ||
        _isKnown(_deduction.Id) || Facts.Selected.Count != _deduction.RequiredFactIds.Length;

    private void ConfirmSelection()
    {
        if (Confirm.Disabled)
            return;

        if (!new HashSet<string>(_deduction.RequiredFactIds).SetEquals(Facts.Selected.Select(fact => fact.Id)))
        {
            Feedback.Text = "CASE_DEDUCTION_NO_MATCH";
            return;
        }
        if (!Array.TrueForAll(_deduction.PrerequisiteIds, _isKnown))
        {
            Feedback.Text = "CASE_DEDUCTION_MISSING_CONTEXT";
            return;
        }

        Deduced?.Invoke(_deduction);
        RefreshProgress();
        Select(_deduction);
    }

    private void RefreshProgress()
    {
        foreach (var (deduction, button) in _topicButtons)
            button.Text = _isKnown(deduction.Id) ? $"✓ {Tr(deduction.Question)}" : Tr(deduction.Question);
        Progress.Text = string.Format(Tr("CASE_DEDUCTION_PROGRESS"),
            _topicButtons.Keys.Count(deduction => _isKnown(deduction.Id)), _topicButtons.Count);
    }

    private void Close()
    {
        if (!Visible)
            return;

        Hide();
        GetTree().Paused = _previousPause;
        Input.MouseMode = _previousMouseMode;
        Closed?.Invoke();
    }
}
