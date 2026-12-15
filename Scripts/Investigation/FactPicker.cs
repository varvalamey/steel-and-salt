using System;
using System.Collections.Generic;
using Godot;
using SteelAndSalt.Journal;

namespace SteelAndSalt.Investigation;

public partial class FactPicker : GridContainer
{
    [Export] private bool ShowDescriptions { get; set; } = true;

    public event Action SelectionChanged;
    public event Action<CaseFact> FactViewed;
    public IReadOnlyList<CaseFact> Selected => _selected;

    private readonly List<CaseFact> _selected = new();

    public Button Populate(IEnumerable<CaseFact> facts, int selectionLimit)
    {
        _selected.Clear();
        foreach (var child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        Button first = null;
        foreach (var fact in facts)
        {
            var button = JournalCard.Create(Tr(fact.Title), ShowDescriptions ? Tr(fact.JournalText).ToString() : "");
            button.ToggleMode = true;
            button.FocusEntered += () => FactViewed?.Invoke(fact);
            button.Pressed += () => FactViewed?.Invoke(fact);
            string text = button.Text;
            button.Toggled += enabled =>
            {
                if (enabled && _selected.Count >= selectionLimit)
                {
                    button.SetPressedNoSignal(false);
                    return;
                }

                if (enabled)
                    _selected.Add(fact);
                else
                    _selected.Remove(fact);
                button.Text = enabled ? $"✓ {text}" : text;
                SelectionChanged?.Invoke();
            };
            AddChild(button);
            first ??= button;
        }
        return first;
    }

    public void Lock()
    {
        foreach (Button button in GetChildren())
        {
            if (button.ButtonPressed)
            {
                button.AddThemeStyleboxOverride("disabled", button.GetThemeStylebox("pressed"));
                button.AddThemeColorOverride("font_disabled_color", button.GetThemeColor("font_pressed_color"));
            }
            button.Disabled = true;
        }
    }
}
