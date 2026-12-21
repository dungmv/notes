#if DEBUG
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Notes;

public sealed partial class MainPage
{
    private async Task VerifyOffline(string root)
    {
        var passed = new List<string>();
        try
        {
            Trace(root, "start");
            var folder = offline!.Call<string>(new WireObject { ["type"] = "create_folder", ["name"] = "Công việc" });
            Trace(root, "folder-created");
            RefreshFolders(folder);
            CreateNote();
            var target = currentNote ?? throw new InvalidOperationException("CreateNote did not open an editor.");
            var field = TextField(blockOrder[0]);
            const string title = "Đề xuất Tiếng Việt 😀";
            await EnterAcceptanceText(field, title);
            Require(GetNote(target.Id).Title == title && Status.Text == "Đã lưu", "Native edit and commit");
            GlobalSearch.Text = "de xuat tieng viet";
            RefreshNotes();
            var found = NoteList.Items.Cast<NoteRow>().Select(row => row.Note).ToArray();
            Require(found.Length == 1 && found[0].Id == target.Id,
                $"FTS5 search from WinUI (found={found.Length} titles=[{string.Join(" | ", found.Select(item => item.Title))}])");
            FindQuery.Text = "tieng viet";
            FindNext();
            var expectedStart = title.IndexOf("Tiếng", StringComparison.Ordinal);
            Require(Selection(field) == (expectedStart, expectedStart + "Tiếng Việt".Length), "Find original UTF-16 range");
            Format("bold");
            Require(field.Content.Marks.Single().Style == "bold", "Native selection and bold");
            History(false);
            Require(field.Content.Marks.Length == 0, "Native undo");
            History(true);
            Require(field.Content.Marks.Single().Style == "bold", "Native redo");
            passed.Add("WinUI edit, ACK, Unicode search, rich text, undo and redo");
            Trace(root, "step1-text");

            var expected = revision;
            var attempts = 0;
            try
            {
                Commit(() =>
                {
                    if (attempts++ == 0) throw new IOException("Simulated write failure");
                    return offline.Apply(expected, [Replace(field, title.Length, title.Length, "!")], false);
                });
            }
            catch (InvalidOperationException error) when (error.InnerException is IOException) { }
            Require(pending is not null && ReadOnlyNote && !TryCloseEditor() &&
                GetNote(target.Id).Title == title, "Preserve the pending edit and block navigation on write failure");
            RetryClick(RetryButton, new RoutedEventArgs());
            Require(pending is null && revision == expected + 1 && !ReadOnlyNote &&
                GetNote(target.Id).Title == title + "!", "Retry the pending write on its original note once");
            passed.Add("WinUI pending state, navigation guard and retry after an injected error");
            Trace(root, "step2-retry");

            CreateNote();
            var source = currentNote ?? throw new InvalidOperationException("Source note missing.");
            field = TextField(blockOrder[0]);
            await EnterAcceptanceText(field, "Nguồn");
            RestoreSelection(field, 5, 5);
            InsertNoteLink(field.Id, 5, 5, target, null);
            var tail = TextField(blockOrder[^1]);
            InsertNoteLink(tail.Id, 0, 0, target, "Nhãn riêng");
            OpenLinkedNote(target.Id);
            Require(currentNote?.Id == target.Id, "Open a link by stable note ID");
            await EnterAcceptanceText(TextField(blockOrder[0]), "Đích đã đổi tên");
            offline.Call(new WireObject { ["type"] = "move_note", ["id"] = target.Id, ["folder"] = "inbox" });
            SetCurrent(GetNote(source.Id));
            RequireLinkLabels("Đích đã đổi tên", "Nhãn riêng");
            passed.Add("Link insertion, navigation, rename, move and both label modes");
            Trace(root, "step3-links");

            CreateNote();
            var checklist = currentNote ?? throw new InvalidOperationException("Checklist note missing.");
            await EnterAcceptanceText(TextField(blockOrder[0]), "[] ");
            var firstId = blockOrder[0];
            Require(FieldFor(firstId)?.Checklist == true, "Automatic checklist conversion");
            var firstChecklistField = TextField(firstId);
            Require(ReadText(firstChecklistField) == "", "Empty checklist has no editable spacer");
            await EnterAcceptanceText(TextField(firstId), "Mục đầu");
            Apply(new WireObject { ["type"] = "split_checklist", ["id"] = firstId, ["offset"] = "Mục đầu".Length, ["new_id"] = "acceptance-tail" });
            Apply(new WireObject { ["type"] = "indent", ["id"] = "acceptance-tail", ["delta"] = 1 });
            await EnterAcceptanceText(TextField("acceptance-tail"), "Mục sau");
            Require(blockData["acceptance-tail"].Depth == 1, "Checklist indent preserved");
            ChecklistSort.IsChecked = true;
            ChecklistSortClick(ChecklistSort, new RoutedEventArgs());
            Require(ReadText(firstChecklistField) == "Mục đầu", "Checkbox marker is outside the editable range");
            RestoreSelection(firstChecklistField, 2, 2);
            ToggleLibraryChecklist(firstId);
            Require(librarySegments.Take(2).Select(segment => segment.Id)
                    .SequenceEqual(new[] { "acceptance-tail", firstId }) && Selection(firstChecklistField) == (2, 2),
                "Checklist sorts the checked item while preserving its text caret");
            ToggleLibraryChecklist(firstId);
            Require(librarySegments.Take(2).Select(segment => segment.Id).SequenceEqual(new[] { firstId, "acceptance-tail" }),
                "Unchecked checklist item returns to its group");
            passed.Add("Checklist conversion, split, indent, sort and toggle");
            Trace(root, "step4-checklist");

            CreateNote();
            var photo = currentNote ?? throw new InvalidOperationException("Photo note missing.");
            field = TextField(blockOrder[0]);
            await EnterAcceptanceText(field, "Tiếng Việt 😀");
            Trace(root, "img-before-clipboard");
            await PasteFixtureBitmap(field);
            Trace(root, "img-after-clipboard");
            Require(blockOrder.Count == 3, "Insert bitmap between two text blocks");
            SetCurrent(null);
            offline.Dispose();
            Trace(root, "img-before-reopen");
            offline = OfflineSession.Open(root, LocalDbKeyStore.LoadOrCreate(root));
            Trace(root, "img-after-reopen");
            RefreshFolders("all");
            SetCurrent(GetNote(photo.Id));
            Require(blockData[blockOrder[1]].Kind == "image" && ReadEmbeddedImage(blockOrder[1]) &&
                ReadText(TextField(blockOrder[0])) == "Tiếng" && ReadText(TextField(blockOrder[2])) == " Việt 😀",
                "Reload bitmap from SQLite metadata and blob");
            SetCurrent(GetNote(checklist.Id));
            Require(blockData[firstId] is { Checked: false } &&
                blockData["acceptance-tail"].Depth == 1 &&
                offline.Call<bool>(new WireObject { ["type"] = "checklist_sort" }), "Reload persisted checklist items and setting");
            passed.Add("Bitmap DataPackage, PNG encoding, caret position, blob rendering and reopen");
            Trace(root, "step5-image");

            SetCurrent(GetNote(target.Id));
            ToggleNoteDeletion(GetNote(target.Id));
            RefreshFolders("trash");
            SetCurrent(GetNote(target.Id));
            Require(currentNote?.Deleted == true && ReadOnlyNote, "WinUI trash and read-only rendering");
            ToggleNoteDeletion(GetNote(target.Id));
            Require(GetNote(target.Id).Deleted == false && GetNote(target.Id).FolderId == "inbox",
                "Restore note to previous folder");
            passed.Add("Soft deletion and restoration on the same stable ID");
            Trace(root, "step6-trash");

            await VerifyNoteSelection();
            passed.Add("Whole-note selection across a table, including empty cells, copy, replace and undo");
            await VerifyNoteContextMenu();
            passed.Add("WinUI row menu invokes pin on the target without switching the current editor");

            WriteAcceptanceResult(root, passed, null);
        }
        catch (Exception error)
        {
            WriteAcceptanceResult(root, passed, error.ToString());
        }
        finally
        {
            CloseSession();
            Application.Current.Exit();
        }
    }

    private async Task VerifyNoteContextMenu()
    {
        RefreshFolders("all");
        CreateNote();
        var activeId = currentNote!.Id;
        var targetId = offline!.Call<string>(new WireObject { ["type"] = "create_note", ["folder"] = "inbox" });
        RefreshNotes();
        var target = NoteList.Items.Cast<NoteRow>().Single(row => row.Note.Id == targetId);
        NoteList.ScrollIntoView(target);
        NoteList.UpdateLayout();
        var container = NoteList.ContainerFromItem(target) as ListViewItem;
        var menu = container?.ContextFlyout as MenuFlyout
            ?? throw new InvalidOperationException("Target row has no context menu.");
        menu.ShowAt(container);
        Require(menu.Items.OfType<MenuFlyoutItem>().Select(item => item.Text).SequenceEqual(
            new[] { "Ghim", "Sửa tag", "Khóa ghi chú", "Di chuyển", "Xuất ghi chú", "Xóa" }),
            "Context menu reflects an unlocked, unpinned note");
        var pin = new MenuFlyoutItemAutomationPeer((MenuFlyoutItem)menu.Items[0]);
        ((IInvokeProvider)pin.GetPattern(PatternInterface.Invoke)).Invoke();
        for (var attempt = 0; attempt < 20 && !GetNote(targetId).Pinned; attempt++)
            await Task.Delay(25);
        menu.Hide();
        Require(GetNote(targetId).Pinned && currentNote?.Id == activeId && !GetNote(activeId).Pinned,
            "Pin targets the row where the menu opened");
    }

    private async Task VerifyNoteSelection()
    {
        CreateNote();
        var first = TextField(blockOrder[0]);
        await EnterAcceptanceText(first, "Trước 😀");
        RestoreSelection(first, first.Content.Text.Length, first.Content.Text.Length);
        InsertTableClick(TableMenuButton, new RoutedEventArgs());
        var table = blockOrder[1];
        var tail = TextField(blockOrder[^1]);
        await EnterAcceptanceText(tail, "Sau bảng");
        await EnterAcceptanceText(FieldFor(table, new Cell(0, 0))!, "Ô đầu");

        var anchor = librarySpans[0].Start;
        var end = librarySpans[^1].End;
        SelectLibraryCanvas(libraryCanvas, anchor, end);
        Require(CurrentLibrarySelection() is { } selection && selection.Anchor.Id == first.Id && selection.Active.Id == tail.Id,
            "Whole-note selection retains both text endpoints");
        Require(BuildLibraryClipboard(anchor, end).Text == "Trước 😀\r\nÔ đầu\t\r\n\t\r\nSau bảng",
            "Whole-note clipboard text retains note order and the rows and columns");

        var before = revision;
        DispatchLibraryEdit(CanvasCommand.Insert, anchor, end, "Dòng một\rDòng hai");
        Require(revision == before + 1 && blockOrder.Count == 2 && !blockData.ContainsKey(table) &&
            ReadText(TextField(blockOrder[0])) == "Dòng một" && ReadText(TextField(blockOrder[1])) == "Dòng hai",
            "Replace across the table in one edit");
        History(false);
        Require(blockOrder.Count == 3 && ReadNativeTestField(table, new Cell(0, 0)) == "Ô đầu" &&
            ReadText(TextField(blockOrder[^1])) == "Sau bảng", "Undo restores the table and trailing paragraph");
    }

    private sealed record TestField(MainPage Page, string Id, Cell? Cell)
    {
        private Block Block => Page.blockData[Id];
        internal RichText Content => Cell is { } cell ? Block.Rows![cell.Row][cell.Column] : Block.Content!;
        internal bool Checklist => Block.Kind == "checklist";
        internal string? ParagraphStyle => Block.Style;
    }

    private TestField TextField(string id) => new(this, id, null);

    private TestField? FieldFor(string id, Cell? cell = null) =>
        librarySegments.Any(segment => segment.Id == id && segment.Cell == cell && !segment.Embed)
            ? new(this, id, cell) : null;

    private string ReadText(TestField field) => ReadNativeTestField(field.Id, field.Cell).Replace('\v', '\n');

    private bool ReadEmbeddedImage(string id)
    {
        var index = Array.FindIndex(librarySegments, segment => segment.Id == id && segment.Embed);
        return index >= 0 && HasLibraryEmbeddedObject(libraryCanvas, librarySpans[index].Start);
    }

    private void RestoreSelection(TestField field, int start, int end) =>
        Require(RestoreLibrarySelection(new LibrarySelection(new LibraryPoint(field.Id, field.Cell, start),
            new LibraryPoint(field.Id, field.Cell, end))), "Focus the requested native range");

    private (int Start, int End) Selection(TestField field)
    {
        var selection = CurrentLibrarySelection();
        Require(selection?.Anchor.Id == field.Id && selection.Anchor.Cell == field.Cell &&
            selection.Active.Id == field.Id && selection.Active.Cell == field.Cell, "Selection belongs to the requested range");
        return (selection!.Anchor.Offset, selection.Active.Offset);
    }

    private async Task EnterAcceptanceText(TestField field, string text, bool expectFailure = false)
    {
        var previous = revision;
        RestoreSelection(field, 0, field.Content.Text.Length);
        Require(GetLibraryCanvasSelection(libraryCanvas, out var range), "Read the native selection before editing");
        DispatchLibraryEdit(CanvasCommand.Insert, range.Start, range.End, text);
        if (finishTyping is not null)
        {
            Require(revision == previous && Status.Text == "Đang lưu…", "Preview must not acknowledge a pending edit");
            for (var attempt = 0; finishTyping is not null && attempt < 200; attempt++)
                await Task.Delay(10);
            Require(finishTyping is null, "Timed out waiting for the durable edit");
        }
        Require(expectFailure ? pending is not null && revision == previous : revision > previous,
            $"Unexpected native write result. State: {Status.Text}.");
    }

    private static object Replace(TestField field, int start, int end, string text) =>
        new WireObject { ["type"] = "replace", ["id"] = field.Id, ["cell"] = field.Cell, ["start"] = start, ["end"] = end, ["text"] = text };

    private void ApplyExternal(TestField field, int offset) => Apply(Replace(field, offset, offset, "✓ "), external: true);

    private bool CanvasProjectionMatchesCore() => librarySegments.Where(segment => !segment.Embed)
        .All(segment => ReadNativeTestField(segment.Id, segment.Cell).Replace('\v', '\n') ==
            new TestField(this, segment.Id, segment.Cell).Content.Text);

    private void RequireLinkLabels(params string[] expected)
    {
        var labels = blockOrder.Where(id => blockData[id].Kind == "note_link")
            .Select(id => ReadNativeTestField(id).TrimEnd('\u0015', '\0')).ToArray();
        Require(labels.Length == expected.Length && labels.Zip(expected, (text, label) =>
            text.EndsWith(label, StringComparison.Ordinal)).All(match => match),
            $"Rendered link labels [{string.Join(" | ", labels)}] differ from [{string.Join(" | ", expected)}]");
    }

    private static void Require(bool condition, string expectation)
    {
        if (!condition) throw new InvalidOperationException(expectation);
    }

    private static void WriteAcceptanceResult(string root, List<string> passed, string? error)
    {
        Trace(root, $"result error={error ?? "none"} passed={passed.Count}");
        File.WriteAllText(Path.Combine(root, "winui-acceptance.json"),
            JsonSerializer.Serialize(new { passed, error }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void Trace(string root, string message)
    {
        try { File.AppendAllText(Path.Combine(root, "verify-trace.log"),
            $"{DateTime.Now:HH:mm:ss.fff} {message}\n"); }
        catch { }
    }
}
#endif
