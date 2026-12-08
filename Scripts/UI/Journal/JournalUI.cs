using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SteelAndSalt.Journal;

/// <summary>
/// Окно журнала. Два раздела (Записки / Предметы), переключаются закладками.
/// В каждом разделе первая страница — оглавление (только полученные записи),
/// по ссылке открывается страница записи. Непрочитанные помечены «!», пока страницу не открыли.
/// </summary>
[GlobalClass]
public partial class JournalUI : Control
{
    [Signal] public delegate void OpenedEventHandler();
    [Signal] public delegate void ClosedEventHandler();

    [ExportGroup("Behaviour")]
    [Export] public StringName ToggleAction { get; set; } = "journal_toggle";
    /// <summary>Ставить игру на паузу, пока журнал открыт.</summary>
    [Export] public bool PauseGame { get; set; } = true;
    [Export] public JournalSection StartSection { get; set; } = JournalSection.Notes;

    [ExportGroup("Bookmarks")]
    /// <summary>Контейнер, в котором лежат JournalBookmark (ищутся среди прямых детей).</summary>
    [Export] private Control BookmarkContainer { get; set; }

    [ExportGroup("Contents Page")]
    [Export] private Control ContentsPage { get; set; }
    [Export] private Label ContentsTitle { get; set; }
    [Export] private Container ContentsList { get; set; }
    [Export] private Control ContentsEmptyLabel { get; set; }

    [ExportGroup("Entry Page")]
    [Export] private Control EntryPage { get; set; }
    [Export] private Label EntryTitle { get; set; }
    [Export] private TextureRect EntryIllustration { get; set; }
    [Export] private RichTextLabel EntryText { get; set; }
    [Export] private ScrollContainer EntryScroll { get; set; }
    [Export] private BaseButton BackButton { get; set; }
    [Export] private BaseButton PrevButton { get; set; }
    [Export] private BaseButton NextButton { get; set; }
    [Export] private Label PageNumber { get; set; }

    [ExportGroup("Texts")]
    [Export] private string NotesTitle { get; set; } = "JOURNAL_BOOKMARK_NOTES";
    [Export] private string ItemsTitle { get; set; } = "JOURNAL_BOOKMARK_ITEMS";
    [Export] private string UnreadMarker { get; set; } = "!";
    [Export] private Color UnreadColor { get; set; } = new(0.75f, 0.10f, 0.05f);

    public bool IsOpen => Visible;
    public JournalSection CurrentSection { get; private set; }
    /// <summary>Открытая запись; null — показано оглавление.</summary>
    public JournalEntry CurrentEntry { get; private set; }

    private readonly List<JournalBookmark> _bookmarks = new();
    private JournalManager _journal;
    private Input.MouseModeEnum _prevMouseMode;
    private bool _prevPaused;
    private Button _deductionsButton;
    private System.Action _openDeductions;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;   // журнал работает, пока игра на паузе
        Visible = false;
        CurrentSection = StartSection;
        _deductionsButton = GetNodeOrNull<Button>("Book/Bookmarks/Deductions");
        if (_deductionsButton is not null)
            _deductionsButton.Pressed += () =>
            {
                if (_openDeductions is null)
                    return;
                Close();
                _openDeductions.Invoke();
            };

        if (BookmarkContainer is not null)
        {
            foreach (var child in BookmarkContainer.GetChildren())
            {
                if (child is not JournalBookmark bookmark)
                    continue;
                _bookmarks.Add(bookmark);
                bookmark.Pressed += () => ShowContents(bookmark.Section);
            }
        }

        if (BackButton is not null) BackButton.Pressed += () => ShowContents(CurrentSection);
        if (PrevButton is not null) PrevButton.Pressed += () => Flip(-1);
        if (NextButton is not null) NextButton.Pressed += () => Flip(+1);

        _journal = JournalManager.Instance;
        if (_journal is null)
        {
            GD.PushError("JournalUI: autoload JournalManager не найден. Добавь Scripts/UI/Journal/JournalManager.cs в Autoload.");
            return;
        }
        _journal.EntryAdded += OnEntryAdded;
        _journal.EntryUpdated += OnEntryUpdated;
        _journal.UnreadChanged += RefreshBookmarks;
        _journal.Reloaded += OnReloaded;
        RefreshBookmarks();
    }

    public void ConfigureDeductions(System.Action open)
    {
        _openDeductions = open;
        if (IsInstanceValid(_deductionsButton))
            _deductionsButton.Visible = open is not null;
    }

    public override void _ExitTree()
    {
        if (_journal is null || !IsInstanceValid(_journal))
            return;
        _journal.EntryAdded -= OnEntryAdded;
        _journal.EntryUpdated -= OnEntryUpdated;
        _journal.UnreadChanged -= RefreshBookmarks;
        _journal.Reloaded -= OnReloaded;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(ToggleAction) && (IsOpen || !GetTree().Paused))
        {
            Toggle();
            GetViewport().SetInputAsHandled();
        }
        else if (IsOpen && @event.IsActionPressed("ui_cancel"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    // --- Открытие / закрытие ---

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    /// <summary>Открыть журнал. section == null — последний открытый раздел.</summary>
    public void Open(JournalSection? section = null)
    {
        if (!IsOpen)
        {
            _prevMouseMode = Input.MouseMode;
            Input.MouseMode = Input.MouseModeEnum.Visible;
            if (PauseGame)
            {
                _prevPaused = GetTree().Paused;
                GetTree().Paused = true;
            }
            Visible = true;
            EmitSignal(SignalName.Opened);
        }
        ShowContents(section ?? CurrentSection);
    }

    /// <summary>Открыть журнал сразу на странице записи (например, «Прочитать сейчас» после подбора).</summary>
    public void Open(JournalEntry entry)
    {
        Open(entry.Section);
        ShowEntry(entry);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        Visible = false;
        if (PauseGame)
            GetTree().Paused = _prevPaused;
        Input.MouseMode = _prevMouseMode;
        EmitSignal(SignalName.Closed);
    }

    // --- Страницы ---

    /// <summary>Первая страница раздела — оглавление.</summary>
    public void ShowContents(JournalSection section)
    {
        CurrentSection = section;
        CurrentEntry = null;

        if (ContentsPage is not null) ContentsPage.Visible = true;
        if (EntryPage is not null) EntryPage.Visible = false;
        if (ContentsTitle is not null) ContentsTitle.Text = Tr(SectionTitle(section));

        RebuildContents();
        RefreshBookmarks();
    }

    public void ShowEntry(JournalEntry entry)
    {
        if (entry is null || _journal is null || !_journal.Has(entry))
            return;

        CurrentSection = entry.Section;
        CurrentEntry = entry;

        if (ContentsPage is not null) ContentsPage.Visible = false;
        if (EntryPage is not null) EntryPage.Visible = true;

        if (EntryTitle is not null)
            EntryTitle.Text = Tr(entry.Title);

        if (EntryIllustration is not null)
        {
            var picture = entry.Illustration ?? (entry.Section == JournalSection.Items ? entry.Icon : null);
            EntryIllustration.Texture = picture;
            EntryIllustration.Visible = picture is not null;
        }

        UpdateEntryText(entry);
        if (EntryScroll is not null)
            EntryScroll.ScrollVertical = 0;

        UpdatePageNavigation();
        _journal.MarkRead(entry);   // снимает «!» → UnreadChanged → RefreshBookmarks
        RefreshBookmarks();
    }

    private void UpdateEntryText(JournalEntry entry)
    {
        if (EntryText is null)
            return;

        var paragraphs = entry.DescriptionAdditions.Select(text => Tr(text).ToString());
        EntryText.Text = string.Join("\n\n", paragraphs.Prepend(Tr(entry.Description).ToString()));
    }

    /// <summary>Листать записи раздела: -1 — назад, +1 — вперёд.</summary>
    public void Flip(int direction)
    {
        if (CurrentEntry is null || _journal is null)
            return;

        var entries = _journal.GetEntries(CurrentSection);
        int index = entries.IndexOf(CurrentEntry) + direction;
        if (index >= 0 && index < entries.Count)
            ShowEntry(entries[index]);
    }

    private void UpdatePageNavigation()
    {
        var entries = _journal.GetEntries(CurrentSection);
        int index = entries.IndexOf(CurrentEntry);

        if (PageNumber is not null) PageNumber.Text = $"{index + 1} / {entries.Count}";
        if (PrevButton is not null) PrevButton.Disabled = index <= 0;
        if (NextButton is not null) NextButton.Disabled = index >= entries.Count - 1;
    }

    private void RebuildContents()
    {
        if (ContentsList is null || _journal is null)
            return;

        foreach (var child in ContentsList.GetChildren())
        {
            ContentsList.RemoveChild(child);
            child.QueueFree();
        }

        var entries = _journal.GetEntries(CurrentSection);
        if (ContentsEmptyLabel is not null)
            ContentsEmptyLabel.Visible = entries.Count == 0;

        Control first = null;
        for (int i = 0; i < entries.Count; i++)
        {
            var link = CreateContentsLink(entries[i], i + 1, out var button);
            ContentsList.AddChild(link);
            first ??= button;
        }

        // для геймпада/клавиатуры: фокус на первую ссылку
        if (IsOpen && first is not null)
            CallDeferred(MethodName.FocusContentsLink, first);
    }

    private void FocusContentsLink(Control link)
    {
        if (IsOpen && IsInstanceValid(link) && link.IsInsideTree() && link.IsVisibleInTree())
            link.GrabFocus();
    }

    /// <summary>Строка оглавления: [!] [иконка  N. Название]. Тема — вариация «JournalContentsLink».</summary>
    private Control CreateContentsLink(JournalEntry entry, int number, out Button button)
    {
        var row = new HBoxContainer();

        var marker = new Label
        {
            Text = _journal.IsUnread(entry) ? UnreadMarker : "",
            CustomMinimumSize = new Vector2(16, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        marker.AddThemeColorOverride("font_color", UnreadColor);
        row.AddChild(marker);

        button = new Button
        {
            Text = $"{number}. {Tr(entry.Title)}",
            Icon = entry.Icon,
            Flat = true,
            Alignment = HorizontalAlignment.Left,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ThemeTypeVariation = "JournalContentsLink",
        };
        button.AddThemeConstantOverride("icon_max_width", 32);
        button.Pressed += () => ShowEntry(entry);
        row.AddChild(button);

        return row;
    }

    private void RefreshBookmarks()
    {
        foreach (var bookmark in _bookmarks)
        {
            bookmark.SetPressedNoSignal(bookmark.Section == CurrentSection);
            bookmark.SetUnread(_journal?.HasUnread(bookmark.Section) ?? false);
        }
    }

    // --- Реакция на изменения журнала ---

    private void OnEntryAdded(JournalEntry entry)
    {
        if (!IsOpen || entry.Section != CurrentSection)
            return;

        if (CurrentEntry is null)
            RebuildContents();
        else
            UpdatePageNavigation();
    }

    private void OnEntryUpdated(JournalEntry entry)
    {
        if (!IsOpen || entry.Section != CurrentSection)
            return;

        if (CurrentEntry is null)
            RebuildContents();
        else if (CurrentEntry == entry)
            UpdateEntryText(entry);
    }

    private void OnReloaded()
    {
        if (IsOpen)
            ShowContents(CurrentSection);
        else
            CurrentEntry = null;
    }

    private string SectionTitle(JournalSection section) => section switch
    {
        JournalSection.Items => ItemsTitle,
        _ => NotesTitle,
    };
}
