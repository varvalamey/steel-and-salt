using Godot;
using SteelAndSalt.Interaction;
using SteelAndSalt.Investigation;
using SteelAndSalt.Journal;
using SteelAndSalt.Menus;

namespace SteelAndSalt.Audio;

/// <summary>Autoload Sfx. Звуки интерфейса продолжают играть на паузе и при смене сцены.</summary>
public partial class GameAudio : Node
{
    private AudioStreamPlayer _step, _swing, _hit, _clash, _parry;
    private AudioStreamPlayer _click, _page, _pickup;
    private ulong _lastUiFrame = ulong.MaxValue;

    public override void _Ready()
    {
        MenuSettings.ApplySavedVolume();
        _step = CreatePlayer("Step", -10, "step_1", "step_2", "step_3", "step_4");
        _swing = CreatePlayer("Swing", -10, "swing_1", "swing_2");
        _hit = CreatePlayer("Hit", -7, "hit_1", "hit_2");
        _clash = CreatePlayer("Clash", -5, "clash_1", "clash_2");
        _parry = CreatePlayer("Parry", -4, "parry");
        _parry.PitchScale = 1.12f;
        _click = CreatePlayer("Click", -5, "ui");
        _page = CreatePlayer("Page", -9, "page");
        _pickup = CreatePlayer("Pickup", -7, "pickup");
        _click.ProcessMode = _page.ProcessMode = _pickup.ProcessMode = ProcessModeEnum.Always;

        GetTree().NodeAdded += ConnectSounds;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= ConnectSounds;

    private AudioStreamPlayer CreatePlayer(string name, float db, params string[] samples)
    {
        var stream = new AudioStreamRandomizer
        {
            PlaybackMode = AudioStreamRandomizer.PlaybackModeEnum.RandomNoRepeats,
            RandomPitch = 1.035f,
        };
        foreach (var sample in samples)
            stream.AddStream(-1, GD.Load<AudioStream>($"res://assets/sfx/{sample}.wav"));

        var player = new AudioStreamPlayer
        {
            Name = name, Stream = stream, Bus = "SFX", VolumeDb = db, MaxPolyphony = 3,
        };
        AddChild(player);
        return player;
    }

    public void PlayStep(bool fast)
    {
        _step.VolumeDb = fast ? -8 : -10;
        _step.PitchScale = fast ? 1.07f : 1f;
        _step.Play();
    }

    public void PlaySwing() => _swing.Play();

    public void PlayImpact(bool blocked, bool parried) =>
        (parried ? _parry : blocked ? _clash : _hit).Play();

    // Кнопки карточек и выбора улик создаются динамически.
    private void ConnectSounds(Node node)
    {
        switch (node)
        {
            case BaseButton button:
                button.Pressed += IsInJournal(button) ? PlayPage : PlayClick;
                if (button is OptionButton option)
                    option.ItemSelected += OnOptionSelected;
                break;
            case JournalUI journal:
                journal.Opened += PlayPage;
                journal.Closed += PlayPage;
                break;
            case TabContainer tabs:
                tabs.TabChanged += OnOptionSelected;
                break;
            case MenuSettings settings:
                settings.VisibilityChanged += PlayClick;
                break;
            case MenuPause pause:
                // Пропускаем первоначальный Hide в MenuPause._Ready.
                pause.Ready += () => pause.VisibilityChanged += PlayClick;
                break;
            case Interactor interactor:
                interactor.InteractionPerformed += OnInteraction;
                break;
        }
    }

    private static bool IsInJournal(Node node)
    {
        for (var parent = node.GetParent(); parent != null; parent = parent.GetParent())
            if (parent is JournalUI)
                return true;
        return false;
    }

    private void OnInteraction(Node target, int result)
    {
        if (result == (int)InteractionResult.Success &&
            (target is ClueTarget || target is IInteractable { InteractionType: InteractionType.PickUp }))
            _pickup.Play();
    }

    private void OnOptionSelected(long index) => PlayClick();
    private void PlayClick() => PlayUi(_click);
    private void PlayPage() => PlayUi(_page);

    private void PlayUi(AudioStreamPlayer sound)
    {
        // Нажатие и закрытие окна в том же кадре должны прозвучать один раз.
        var frame = Engine.GetProcessFrames();
        if (_lastUiFrame == frame)
            return;
        _lastUiFrame = frame;
        sound.Play();
    }
}
