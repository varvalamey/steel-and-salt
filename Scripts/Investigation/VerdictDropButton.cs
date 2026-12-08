using System;
using Godot;

namespace SteelAndSalt.Investigation;

public partial class VerdictDropButton : Button
{
    public Predicate<string> AcceptsFact { get; set; }
    public Action<string> AssignFact { get; set; }

    public override bool _CanDropData(Vector2 atPosition, Variant data) =>
        data.VariantType == Variant.Type.String && AcceptsFact(data.AsString());

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (_CanDropData(atPosition, data))
            AssignFact(data.AsString());
    }
}
