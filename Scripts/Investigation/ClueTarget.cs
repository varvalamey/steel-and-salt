using Godot;
using SteelAndSalt.Interaction;

namespace SteelAndSalt.Investigation;

public partial class ClueTarget : Interactable
{
    internal const int HintLayer = 20;

    private CaseLevel _case;
    private Label3D _hint;
    private Node3D _revealProp;
    private bool _hideWhenInspected;
    public LevelClue Clue { get; private set; }
    public bool HideWithArena { get; private set; }
    public Vector3 CloseupOffset { get; private set; }
    public Vector3 CloseupFocus { get; private set; }

    public void Configure(CaseLevel level, LevelClue clue, Marker3D marker)
    {
        _case = level;
        Clue = clue;
        Type = InteractionType.Examine;
        MaxDistance = 1.05f;
        PromptText = "CLUE_INSPECT";
        CollisionLayer = 2;
        CollisionMask = 0;
        Monitoring = false;
        Monitorable = false;

        bool useSceneVisual = marker.GetMeta("use_scene_visual", false).AsBool();
        HideWithArena = marker.GetMeta("hide_with_arena", false).AsBool();
        _hideWhenInspected = marker.GetMeta("hide_when_inspected", false).AsBool();
        if (marker.HasMeta("reveal_prop"))
            _revealProp = marker.GetNode<Node3D>(marker.GetMeta("reveal_prop").AsNodePath());
        CloseupOffset = marker.GetMeta("closeup_offset", Vector3.Zero).AsVector3();
        CloseupFocus = marker.GetMeta("closeup_focus", Vector3.Zero).AsVector3();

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

        _hint = new Label3D
        {
            Name = "InspectMarker",
            Visible = false,
            Position = new Vector3(0, marker.GetMeta("hint_height", 0.18f).AsSingle(), 0),
            Text = "◆",
            FontSize = 64,
            PixelSize = 0.0012f,
            OutlineSize = 10,
            OutlineModulate = new Color(0.06f, 0.12f, 0.17f, 0.95f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Layers = 0,
        };
        _hint.SetLayerMaskValue(HintLayer, true);
        AddChild(_hint);
    }

    public void SetDiscoveredArea(bool available)
    {
        if (_revealProp is not null)
            _revealProp.Visible = available;

        bool inspected = _case.HasRecordedFact(Clue.Id);
        Enabled = available && !inspected;
        Visible = available && !(_hideWhenInspected && inspected);
        SetDeferred("collision_layer", Enabled ? 2 : 0);
    }

    // Начало координат игрока у ног. Измеряем до ближайшей точки по высоте тела.
    protected override float DistanceToActor(Vector3 position)
    {
        position.Y = Mathf.Clamp(GlobalPosition.Y, position.Y, position.Y + 1.75f);
        return GlobalPosition.DistanceTo(position);
    }

    internal void UpdateHint(Vector3 position, bool focused, bool showHints)
    {
        float distance = DistanceToActor(position);
        _hint.Visible = Enabled && showHints && distance <= MaxDistance;
        if (!_hint.Visible)
            return;

        float opacity = focused ? 1f : 0.85f * (1f - Mathf.SmoothStep(MaxDistance - 0.2f, MaxDistance, distance));
        _hint.Modulate = new Color(0.69f, 0.86f, 0.94f, opacity);
        _hint.Scale = Vector3.One * (focused ? 1.25f : 1f);
    }

    protected override InteractionResult OnInteract(in InteractionContext context) =>
        _case.Inspect(Clue) ? InteractionResult.Success : InteractionResult.Failed;
}
