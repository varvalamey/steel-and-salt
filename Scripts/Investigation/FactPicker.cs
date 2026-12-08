using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SteelAndSalt.Investigation;

public partial class FactPicker : VBoxContainer
{
    public event Action SelectionChanged;
    public IReadOnlyList<CaseFact> Selected => _selected;

    private static readonly Color CorrectFactColor = new("9be8bc");
    private static readonly StringName[] ButtonTextColors =
    [
        "font_color",
        "font_focus_color",
        "font_hover_color",
        "font_hover_pressed_color",
        "font_pressed_color",
        "font_disabled_color",
    ];

    private readonly List<CaseFact> _selected = new();

    public Button Populate(IEnumerable<CaseFact> facts, IReadOnlyCollection<string> correctFactIds)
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
            var button = new Button
            {
                Text = fact.Title,
                TooltipText = fact.Title,
                ToggleMode = true,
                Alignment = HorizontalAlignment.Left,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            if (correctFactIds.Contains(fact.Id))
                foreach (var color in ButtonTextColors)
                    button.AddThemeColorOverride(color, CorrectFactColor);

            button.Toggled += enabled =>
            {
                if (enabled && _selected.Count >= correctFactIds.Count)
                {
                    button.SetPressedNoSignal(false);
                    return;
                }

                if (enabled)
                    _selected.Add(fact);
                else
                    _selected.Remove(fact);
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
            button.Disabled = true;
    }
}
