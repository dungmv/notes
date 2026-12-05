#if DEBUG
using System.Text.Json;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Notes;

public sealed partial class MainPage
{
    private async Task VerifyOffline(string root)
    {
        var passed = new List<string>();
        try
        {
            Trace(root, "start");
            var folder = offline!.Call<string>(new { type = "create_folder", name = "Công việc" });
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
            Require(pending is not null && field.Control.IsReadOnly && !TryCloseEditor() &&
                GetNote(target.Id).Title == title, "Preserve the pending edit and block navigation on write failure");
            RetryClick(RetryButton, new RoutedEventArgs());
            Require(pending is null && revision == expected + 1 && !field.Control.IsReadOnly &&
                GetNote(target.Id).Title == title + "!", "Retry the pending write on its original note once");
            passed.Add("WinUI pending state, navigation guard and retry after an injected error");
            Trace(root, "step2-retry");

            CreateNote();
            var source = currentNote ?? throw new InvalidOperationException("Source note missing.");
            field = TextField(blockOrder[0]);
            await EnterAcceptanceText(field, "Nguồn");
            field.Control.Document.Selection.SetRange(5, 5);
            InsertNoteLink(field, 5, 5, target, null);
            var tail = TextField(blockOrder[^1]);
            InsertNoteLink(tail, 0, 0, target, "Nhãn riêng");
            OpenLinkedNote(target.Id);
            Require(currentNote?.Id == target.Id, "Open a link by stable note ID");
            await EnterAcceptanceText(TextField(blockOrder[0]), "Đích đã đổi tên");
            offline.Call(new { type = "move_note", id = target.Id, folder = "inbox" });
            SetCurrent(GetNote(source.Id));
            Require(LinkLabels().SequenceEqual(new[] { "Đích đã đổi tên", "Nhãn riêng" }),
                "Refresh the title label while retaining the custom label");
            passed.Add("Link insertion, navigation, rename, move and both label modes");
            Trace(root, "step3-links");

            CreateNote();
            var checklist = currentNote ?? throw new InvalidOperationException("Checklist note missing.");
            await EnterAcceptanceText(TextField(blockOrder[0]), "[] ");
            var firstId = blockOrder[0];
            Require(FieldFor(firstId)?.Checklist == true, "Automatic checklist conversion");
            var checklistCanvas = canvasOf[firstId];
            var firstChecklistField = TextField(firstId);
            var row = checklistCanvas.ListMarkers[firstChecklistField.Line!];
            var marker = (ToggleButton)row.Marker;
            for (var attempt = 0; marker.ActualWidth == 0 && attempt < 100; attempt++)
                await Task.Delay(25);
            Require(row.Gutter.Visibility == Visibility.Visible && marker.ActualWidth == 16 && marker.ActualHeight == 16 &&
                ReadTom(checklistCanvas.Box) == "", "Empty checklist has a 16-DIP toggle and no editable spacer");
            await EnterAcceptanceText(TextField(firstId), "Mục đầu");
            Apply(new { type = "split_checklist", id = firstId, offset = "Mục đầu".Length, new_id = "acceptance-tail" });
            Apply(new { type = "indent", id = "acceptance-tail", delta = 1 });
            await EnterAcceptanceText(TextField("acceptance-tail"), "Mục sau");
            Require(FieldFor("acceptance-tail")?.Line?.Depth == 1, "Checklist indent preserved");
            ChecklistSort.IsChecked = true;
            ChecklistSortClick(ChecklistSort, new RoutedEventArgs());
            Require(ReadTom(checklistCanvas.Box) == "Mục đầu\rMục sau", "Checkbox margins do not add text positions");
            RestoreSelection(firstChecklistField, 2, 2);
            var toggle = (IToggleProvider)new ToggleButtonAutomationPeer(marker).GetPattern(PatternInterface.Toggle);
            toggle.Toggle();
            Require(canvasOf[firstId].Lines.Select(line => line.Id).Take(2)
                    .SequenceEqual(new[] { "acceptance-tail", firstId }) &&
                    checklistCanvas.Box.Document.Selection.StartPosition == firstChecklistField.Line!.TomStart + 2,
                "Checklist sorts the checked item while preserving its text caret");
            toggle.Toggle();
            Require(canvasOf[firstId].Lines.Select(line => line.Id).Take(2)
                    .SequenceEqual(new[] { firstId, "acceptance-tail" }),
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
            var image = ((Panel)views[blockOrder[1]].Root).Children.OfType<Image>().Single();
            for (var attempt = 0; image.Source is null && attempt < 100; attempt++) await Task.Delay(25);
            Require(image.Source is not null && ReadText(TextField(blockOrder[0])) == "Tiếng" &&
                ReadText(TextField(blockOrder[2])) == " Việt 😀", "Reload bitmap from SQLite metadata and blob");
            SetCurrent(GetNote(checklist.Id));
            Require(FieldFor(firstId)?.Line is { Checked: false } &&
                FieldFor("acceptance-tail")?.Line?.Depth == 1 &&
                offline.Call<bool>(new { type = "checklist_sort" }), "Reload persisted checklist items and setting");
            passed.Add("Bitmap DataPackage, PNG encoding, caret position, blob rendering and reopen");
            Trace(root, "step5-image");

            SetCurrent(GetNote(target.Id));
            DeleteClick(DeleteButton, new RoutedEventArgs());
            RefreshFolders("trash");
            SetCurrent(GetNote(target.Id));
            Require(currentNote?.Deleted == true && ReadOnlyNote, "WinUI trash and read-only rendering");
            DeleteClick(DeleteButton, new RoutedEventArgs());
            Require(GetNote(target.Id).Deleted == false && GetNote(target.Id).FolderId == "inbox",
                "Restore note to previous folder");
            passed.Add("Soft deletion and restoration on the same stable ID");
            Trace(root, "step6-trash");

            await VerifyNoteSelection();
            passed.Add("Whole-note selection across a table, including empty cells, copy, replace and undo");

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

    private async Task VerifyNoteSelection()
    {
        CreateNote();
        var first = TextField(blockOrder[0]);
        await EnterAcceptanceText(first, "Trước 😀");
        RestoreSelection(first, first.Content.Text.Length, first.Content.Text.Length);
        InsertTableClick(TableMenuButton, new RoutedEventArgs());
        var table = views[blockOrder[1]];
        var tail = TextField(blockOrder[^1]);
        await EnterAcceptanceText(tail, "Sau bảng");
        var cell = table.Fields[0];
        await EnterAcceptanceText(cell, "Ô đầu");

        foreach (var field in new[] { first, table.Fields[^1], tail })
        {
            RestoreSelection(field, 0, 0);
            SelectNote(field.Control);
            Require(NoteTextControls().All(box =>
                    box.Document.Selection.StartPosition == 0 &&
                    box.Document.Selection.EndPosition == ReadTom(box).Length) &&
                table.SelectionOutline.Visibility == Visibility.Visible,
                "Whole-note selection includes both text groups, all populated cells and the empty table area");
            ClearNoteSelection();
            Require(NoteTextControls().All(box => box.Document.Selection.Length == 0) &&
                table.SelectionOutline.Visibility == Visibility.Collapsed,
                "Clearing a whole-note selection removes every highlight");
        }
        Require(NoteSelectionText() == "Trước 😀\r\nÔ đầu\t\r\n\t\r\nSau bảng",
            "Whole-note clipboard text retains note order and the rows and columns");

        SelectNote(tail.Control);
        var before = revision;
        ReplaceNoteSelection("Dòng một\rDòng hai");
        Require(revision == before + 1 && blockOrder.Count == 2 && views.Count == 0 &&
            TextField(blockOrder[0]).Content.Text == "Dòng một" &&
            TextField(blockOrder[1]).Content.Text == "Dòng hai", "Replace across the table in one edit");
        History(false);
        Require(blockOrder.Count == 3 && views[blockOrder[1]].Fields[0].Content.Text == "Ô đầu" &&
            TextField(blockOrder[^1]).Content.Text == "Sau bảng", "Undo restores the table and trailing paragraph");
    }

    private async Task EnterAcceptanceText(Field field, string text, bool expectFailure = false)
    {
        for (var attempt = 0; !field.Control.IsLoaded && attempt < 100; attempt++) await Task.Delay(25);
        Require(field.Control.IsLoaded, "RichEditBox loaded");
        var previous = revision;
        field.Control.Focus(FocusState.Programmatic);
        if (field.Line is { } line)
        {
            // Ghi vào đúng span nội dung của dòng trong canvas dùng chung.
            field.Control.Document.GetRange(line.TomStart, line.TomEnd)
                .SetText(TextSetOptions.None, text);
        }
        else field.Control.Document.SetText(TextSetOptions.None, text);
        // RichEditBox raises TextChanged through the XAML dispatcher.
        for (var attempt = 0; revision == previous && pending is null && attempt < 100; attempt++) await Task.Delay(25);
        Require(expectFailure ? pending is not null && revision == previous : revision > previous,
            $"Unexpected RichEditBox write result. State: {Status.Text}.");
    }

    private IEnumerable<string> LinkLabels() => blockOrder
        .Where(id => views.TryGetValue(id, out var view) && view.Kind == "note_link")
        .Select(id => (string)((Panel)views[id].Root).Children.OfType<Button>().First().Content);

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
