using Godot;
using SteelAndSalt.Interaction;

namespace SteelAndSalt.Investigation;

public partial class ClueTarget : Interactable
{
    private CaseLevel _case;
    public LevelClue Clue { get; private set; }

    public void Configure(CaseLevel level, LevelClue clue)
    {
        _case = level;
        Clue = clue;
        Type = InteractionType.Examine;
        PromptText = "CLUE_INSPECT";
        CollisionLayer = 2;
        CollisionMask = 0;
        Monitoring = false;
        Monitorable = false;

        var bounds = clue.Mesh?.GetAabb() ?? new Aabb(-Vector3.One * 0.25f, Vector3.One * 0.5f);
        if (clue.VisualScene is not null)
            AddChild(clue.VisualScene.Instantiate());
        else if (clue.Mesh is not null)
            AddChild(new MeshInstance3D { Mesh = clue.Mesh });

        var size = clue.HitboxSize == Vector3.Zero ? bounds.Size.Max(Vector3.One * 0.4f) : clue.HitboxSize;
        AddChild(new CollisionShape3D
        {
            Position = bounds.GetCenter(),
            Shape = new BoxShape3D { Size = size },
        });
    }

    public void SetDiscoveredArea(bool available)
    {
        if (Enabled == available && Visible == available)
            return;

        Enabled = available;
        Visible = available;
        SetDeferred("collision_layer", available ? 2 : 0);
    }

    protected override InteractionResult OnInteract(in InteractionContext context) =>
        _case.Inspect(Clue) ? InteractionResult.Success : InteractionResult.Failed;
}
