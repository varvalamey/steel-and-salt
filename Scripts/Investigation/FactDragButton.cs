using Godot;

namespace SteelAndSalt.Investigation;

public partial class FactDragButton : Button
{
    public string FactId { get; set; }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        SetDragPreview(new Label { Text = Tr(Text) });
        return FactId;
    }
}
