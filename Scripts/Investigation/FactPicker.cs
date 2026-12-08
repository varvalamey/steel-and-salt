using System;
using System.Collections.Generic;
using Godot;

namespace SteelAndSalt.Investigation;

public partial class FactPicker : VBoxContainer
{
    public event Action SelectionChanged;
    public IReadOnlyList<CaseFact> Selected => _selected;

    private readonly List<CaseFact> _selected = new();

    public Button Populate(IEnumerable<CaseFact> facts, int limit)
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
            button.Toggled += enabled =>
            {
                if (enabled && _selected.Count >= limit)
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
