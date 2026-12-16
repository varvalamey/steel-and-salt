using Godot;

namespace SteelAndSalt.Journal;

internal static class JournalCard
{
    public static Button Create(string title, string description = "", string marker = "")
    {
        return new Button
        {
            Text = string.IsNullOrEmpty(description) ? marker + title : $"{marker}{title}\n{description}",
            TooltipText = string.IsNullOrEmpty(description) ? title : $"{title}\n\n{description}",
            Alignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            CustomMinimumSize = new Vector2(0, string.IsNullOrEmpty(description) ? 48 : 96),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
        };
    }
}
