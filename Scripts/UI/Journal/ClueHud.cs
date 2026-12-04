using Godot;
using SteelAndSalt.Interaction;

namespace SteelAndSalt.Journal;

public partial class ClueHud : CanvasLayer
{
    [Export] private Interactor ClueInteractor { get; set; }

    private Label _prompt;
    private Label _fact;
    private Timer _factTimer;

    public override void _Ready()
    {
        _prompt = GetNode<Label>("InspectPrompt");
        _fact = GetNode<Label>("Fact");
        _factTimer = GetNode<Timer>("FactTimer");
        _factTimer.Timeout += _fact.Hide;
        ClueInteractor.PromptChanged += UpdatePrompt;
        ClueInteractor.InteractionPerformed += ShowFact;
    }

    public override void _ExitTree()
    {
        if (!IsInstanceValid(ClueInteractor))
            return;

        ClueInteractor.PromptChanged -= UpdatePrompt;
        ClueInteractor.InteractionPerformed -= ShowFact;
    }

    private void UpdatePrompt(InteractionPrompt? prompt)
    {
        _prompt.Visible = prompt is { Available: true };
        if (_prompt.Visible)
            _prompt.Text = $"[E] {prompt.Value.Data.PromptText}";
    }

    private void ShowFact(Node target, int result)
    {
        if (result != (int)InteractionResult.Success || target is not JournalPickup { Entry: { } entry })
            return;

        _fact.Text = Tr(entry.Description);
        _fact.Show();
        _factTimer.Start();
    }
}
