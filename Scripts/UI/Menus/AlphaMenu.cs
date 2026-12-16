using Godot;
using SteelAndSalt.Investigation;
using SteelAndSalt.Journal;

namespace SteelAndSalt.Menus;

public partial class AlphaMenu : Button
{
    private const string Level = "res://Scenes/victim's_flat.tscn";
    private PopupPanel _popup;
    private bool _wasPaused;
    private Input.MouseModeEnum _mouseMode;

    public override void _Ready()
    {
        Visible = ProjectSettings.GetSetting("application/config/alpha_stage_select", false).AsBool();
        SetProcessInput(Visible);
        Pressed += Open;
    }

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Keycode: Key.F2, Pressed: true, Echo: false })
        {
            GetViewport().SetInputAsHandled();
            Open();
        }
    }

    private void Open()
    {
        if (_popup != null)
            return;

        var tree = GetTree();
        _wasPaused = tree.Paused;
        _mouseMode = Input.MouseMode;
        tree.Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _popup = new PopupPanel { ProcessMode = ProcessModeEnum.Always, Exclusive = true };
        var panel = new PanelContainer { Theme = GD.Load<Theme>("res://Scenes/Prefabs/UI/JournalTheme.tres") };
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 10);
        var title = new Label { Text = "ALPHA_TITLE", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 24);
        page.AddChild(title);
        page.AddChild(new Label { Text = "ALPHA_NOTICE", HorizontalAlignment = HorizontalAlignment.Center });
        HBoxContainer Row()
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            page.AddChild(row);
            return row;
        }

        void Add(Container row, string label, CaseLevel.Stage stage, int phase = 0)
        {
            var button = new Button
            {
                Text = string.Format(Tr(label), phase + 1),
                CustomMinimumSize = new Vector2(228, 38),
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            button.Pressed += () => Start(stage, phase);
            row.AddChild(button);
        }

        var investigation = Row();
        Add(investigation, "ALPHA_FLAT", CaseLevel.Stage.Flat);
        Add(investigation, "ALPHA_DEDUCTIONS", CaseLevel.Stage.Deductions);
        Add(page, "ALPHA_CIRCLE", CaseLevel.Stage.Circle);
        for (int i = 0; i < 3; i++)
        {
            var phase = Row();
            Add(phase, "ALPHA_DUEL", CaseLevel.Stage.Duel, i);
            Add(phase, "ALPHA_QUESTION", CaseLevel.Stage.Interrogation, i);
        }
        var finale = Row();
        Add(finale, "ALPHA_VERDICT", CaseLevel.Stage.Verdict);
        Add(finale, "ALPHA_ENDING", CaseLevel.Stage.Ending);
        var back = new Button { Text = "MENU_BACK" };
        back.Pressed += _popup.Hide;
        page.AddChild(back);
        panel.AddChild(page);
        _popup.AddChild(panel);
        AddChild(_popup);
        _popup.PopupHide += () =>
        {
            tree.Paused = _wasPaused;
            Input.MouseMode = _mouseMode;
            _popup.QueueFree();
            _popup = null;
        };
        _popup.PopupCentered();
        back.GrabFocus();
    }

    private void Start(CaseLevel.Stage stage, int phase)
    {
        var tree = GetTree();
        _popup.Hide();
        var error = tree.ChangeSceneToFile(Level);
        if (error != Error.Ok)
        {
            GD.PushError($"Could not start alpha stage: {error}");
            return;
        }
        tree.Paused = false;
        JournalManager.Instance.Clear();
        CaseLevel.NextStart = (stage, phase);
    }
}
