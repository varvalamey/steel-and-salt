using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SteelAndSalt.Investigation;

public partial class CaseDeductions : CanvasLayer
{
    [Export] private VBoxContainer Topics { get; set; }
    [Export] private FactPicker Facts { get; set; }
    [Export] private Label Feedback { get; set; }
    [Export] private Button Confirm { get; set; }
    [Export] private Button Back { get; set; }

    public event Action<CaseDeduction> Deduced;
    public event Action Closed;

    private CaseDeduction _deduction;
    private Func<CaseFact[]> _getFacts;
    private Predicate<string> _isKnown;
    private bool _previousPause;
    private Input.MouseModeEnum _previousMouseMode;

    public override void _Ready()
    {
        Facts.SelectionChanged += UpdateConfirm;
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

    public void Present(IEnumerable<CaseDeduction> deductions, Func<CaseFact[]> getFacts, Predicate<string> isKnown)
    {
        _getFacts = getFacts;
        _isKnown = isKnown;
        _deduction = null;
        Facts.Populate(Array.Empty<CaseFact>(), Array.Empty<string>());
        Feedback.Text = "CASE_DEDUCTION_SELECT";
        Confirm.Disabled = true;
        foreach (var child in Topics.GetChildren())
        {
            Topics.RemoveChild(child);
            child.QueueFree();
        }

        Button first = null;
        var group = new ButtonGroup();
        foreach (var deduction in deductions)
        {
            var button = new Button
            {
                Text = deduction.Question,
                TooltipText = deduction.Question,
                ToggleMode = true,
                ButtonGroup = group,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            button.Pressed += () => Select(deduction);
            Topics.AddChild(button);
            first ??= button;
        }

        _previousPause = GetTree().Paused;
        _previousMouseMode = Input.MouseMode;
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Show();
        (first ?? Back).GrabFocus();
    }

    private void Select(CaseDeduction deduction)
    {
        _deduction = deduction;
        bool known = _isKnown(deduction.Id);
        Facts.Populate(known ? Array.Empty<CaseFact>() : _getFacts(), deduction.RequiredFactIds);
        Feedback.Text = known ? deduction.JournalText
            : string.Format(Tr("CASE_DEDUCTION_COUNT"), deduction.RequiredFactIds.Length);
        UpdateConfirm();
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

        Deduced?.Invoke(_deduction);
        Select(_deduction);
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
