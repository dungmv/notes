using System.Text.Json;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace Notes;

public sealed partial class MainPage : Page
{
    private readonly Dictionary<string, Block> blockData = [];
    private readonly List<string> blockOrder = [];
    private ulong revision;

    public MainPage()
    {
        InitializeComponent();
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            TableToolbarIcon.Glyph = "\uE80A";

        Loaded += (_, _) => InitializeEditor();
        Unloaded += (_, _) => CloseSession();
        EditorSurface.ActualThemeChanged += (_, _) =>
        {
            if (libraryCanvas != 0 && !IsComposing) TryProjectLibraryCanvas();
        };
        PreviewKeyDown += (_, args) =>
        {
            ResetAutoLock();
            HandleOfflineKeys(args);
        };
        PointerMoved += (_, _) => ResetAutoLock();
        AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => ResetAutoLock()), true);
        Status.Text = "Đang mở ghi chú…";
    }

    private void ShowSnapshot(EditorSnapshot snapshot)
    {
        ReleaseLibraryCanvas();
        revision = snapshot.Revision;
        blockData.Clear();
        blockOrder.Clear();
        foreach (var block in snapshot.Blocks)
        {
            blockData[block.Id] = block;
            blockOrder.Add(block.Id);
        }
        TryProjectLibraryCanvas();
        Report();
    }

    private void EditorSurfaceSizeChanged(object sender, SizeChangedEventArgs args)
    {
        CancelTableResize();
        HideTableHover();
        PlaceLibraryCanvas();
    }

    private void Project(EditorUpdate update, bool redo = false)
    {
        if (update.BaseRevision != revision) throw new InvalidOperationException("Patch revision mismatch.");
        var previousBlock = libraryCanvas != 0 && update.Patches is [{ Type: "upsert", Block: { } next }]
            ? blockData.GetValueOrDefault(next.Id) : null;
        foreach (var patch in update.Patches)
        {
            if (patch.Type == "delete")
            {
                blockData.Remove(patch.Id!);
                blockOrder.Remove(patch.Id!);
            }
            else
            {
                var block = patch.Block!;
                blockData[block.Id] = block;
                if (!blockOrder.Contains(block.Id))
                    blockOrder.Insert(Math.Min(patch.Index, blockOrder.Count), block.Id);
            }
        }
        if (previousBlock is null || (!AlreadyDisplayed(previousBlock, blockData[previousBlock.Id])
            && !TryPatchLibraryText(previousBlock, blockData[previousBlock.Id])))
            TryProjectLibraryCanvas();
        typingPreview = null;
        revision = update.Revision;
        if (update.Patches.Length > 0)
        {
            if (noteOrderBeforeEditing is null && NoteList.SelectedItem is NoteRow row && row.Note.Id == currentNote?.Id)
                noteOrderBeforeEditing = (row.Note.Id, row.Note.Pinned, row.Note.UpdatedAt);
            refreshTimer?.Start();
        }
        Report();
    }

    private static (int Start, int End, string Text) Difference(string old, string current)
    {
        var start = 0;
        while (start < old.Length && start < current.Length && old[start] == current[start]) start++;
        if (start > 0 && (start < old.Length && char.IsLowSurrogate(old[start]) ||
                         start < current.Length && char.IsLowSurrogate(current[start]))) start--;
        var end = old.Length;
        var nextEnd = current.Length;
        while (end > start && nextEnd > start && old[end - 1] == current[nextEnd - 1])
        {
            end--;
            nextEnd--;
        }
        if (end < old.Length && char.IsLowSurrogate(old[end]))
        {
            end++;
            nextEnd++;
        }
        return (start, end, current[start..nextEnd]);
    }

    private void Apply(object operation, bool external = false) => ApplyBatch([operation], external);

    private void ApplyBatch(object[] operations, bool external = false)
    {
        FlushTyping();
        var expected = revision;
        if (offline is { } session) Commit(() => session.Apply(expected, operations, external));
    }

    private void UndoClick(object sender, RoutedEventArgs args) => Run(() => History(false));
    private void RedoClick(object sender, RoutedEventArgs args) => Run(() => History(true));

    private void History(bool redo)
    {
        FlushTyping();
        if (IsComposing || ReadOnlyNote || TryLibraryHistory(redo)) return;
        var expected = revision;
        if (offline is { } session) Commit(() => session.History(expected, redo), redo);
    }

    private static bool IsDown(VirtualKey key) =>
        (InputKeyboardSource.GetKeyStateForCurrentThread(key) & CoreVirtualKeyStates.Down) != 0;

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception error) { Report(error.Message); }
    }

    private void Report(string message = "")
    {
        UpdateEditorCommands();
        Status.Text = message.Length > 0 ? message
            : pending is not null ? "Có thay đổi chưa lưu"
            : finishTyping is not null ? "Đang lưu…"
            : IsComposing ? "Đang nhập…"
            : libraryLoadError is { } error ? error
            : currentNote is null ? "Chọn hoặc tạo ghi chú."
            : currentNote.Deleted ? "Ghi chú đã xóa"
            : "Đã lưu";
    }

#if DEBUG
    private static void VerifyM0Replay()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "M0");
        using var editor = PrototypeEditor.Open();
        using var operations = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "operations-v1.json")));
        using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "expected-v1.json")));
        var revision = editor.Snapshot().Revision;
        foreach (var operation in operations.RootElement.EnumerateArray())
            revision = editor.ApplyJson($$"""{"revision":{{revision}},"operations":[{{operation.GetRawText()}}]}""").Revision;
        using var snapshot = JsonDocument.Parse(editor.SnapshotJson());
        var pass = JsonElement.DeepEquals(snapshot.RootElement, expected.RootElement);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "m0-replay-result.json"),
            JsonSerializer.Serialize(new { pass, status = $"Revision {revision} · Fixture replay {(pass ? "PASS" : "FAIL")}." }));
        Environment.ExitCode = pass ? 0 : 1;
        Application.Current.Exit();
    }

    private static string Summary(List<double> samples)
    {
        if (samples.Count == 0) return "0 samples";
        var sorted = samples.Order().ToArray();
        return $"{sorted.Length} samples, p50 {sorted[(int)Math.Ceiling(sorted.Length * .5) - 1]:F3} ms, "
            + $"p95 {sorted[(int)Math.Ceiling(sorted.Length * .95) - 1]:F3} ms";
    }
#endif
}
