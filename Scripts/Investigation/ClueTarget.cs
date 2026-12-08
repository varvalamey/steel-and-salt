using Godot;
using SteelAndSalt.Interaction;

namespace SteelAndSalt.Investigation;

public partial class ClueTarget : Interactable
{
    private CaseLevel _case;
    private Node3D _revealProp;
    public LevelClue Clue { get; private set; }
    public bool HideWithArena { get; private set; }

    public void Configure(CaseLevel level, LevelClue clue, Marker3D marker)
    {
        _case = level;
        Clue = clue;
        Type = InteractionType.Examine;
        PromptText = "CLUE_INSPECT";
        CollisionLayer = 2;
        CollisionMask = 0;
        Monitoring = false;
        Monitorable = false;

        bool useSceneVisual = marker.GetMeta("use_scene_visual", false).AsBool();
        HideWithArena = marker.GetMeta("hide_with_arena", false).AsBool();
        if (marker.HasMeta("reveal_prop"))
            _revealProp = marker.GetNode<Node3D>(marker.GetMeta("reveal_prop").AsNodePath());

        var mesh = useSceneVisual ? null : clue.Mesh;
        var bounds = mesh?.GetAabb() ?? new Aabb(-Vector3.One * 0.25f, Vector3.One * 0.5f);
        if (!useSceneVisual && clue.VisualScene is not null)
            AddChild(clue.VisualScene.Instantiate());
        else if (mesh is not null)
            AddChild(new MeshInstance3D { Mesh = mesh });

        var size = marker.GetMeta("hitbox_size", clue.HitboxSize).AsVector3();
        AddChild(new CollisionShape3D
        {
            Position = bounds.GetCenter(),
            Shape = new BoxShape3D { Size = size == Vector3.Zero ? bounds.Size.Max(Vector3.One * 0.4f) : size },
        });
    }

    public void SetDiscoveredArea(bool available)
    {
        if (_revealProp is not null)
            _revealProp.Visible = available;

        if (Enabled == available && Visible == available)
            return;

        Enabled = available;
        Visible = available;
        SetDeferred("collision_layer", available ? 2 : 0);
    }

    protected override InteractionResult OnInteract(in InteractionContext context) =>
        _case.Inspect(Clue) ? InteractionResult.Success : InteractionResult.Failed;
}
