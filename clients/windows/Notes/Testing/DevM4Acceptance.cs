#if DEBUG
using System.Text.Json;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using Windows.System;

namespace Notes;

// Harness nghiệm thu M4 bản dev: bảng, tag, Smart Folder, Locked Notes và
// import/export chạy qua FFI thật trên bản build Debug, kết quả ghi JSON.
public sealed partial class MainPage
{
    private async Task VerifyM4(string root)
    {
        var passed = new List<string>();
        try
        {
            TraceM4(root, "start");
            Require(TagsSection.Visibility == Visibility.Collapsed, "Empty Tags section is hidden");

            // 1. Bảng: chèn, thêm hàng, sửa ô, di chuyển, xóa hàng.
            CreateNote();
            var note = currentNote ?? throw new InvalidOperationException("note missing");
            var field = TextField(blockOrder[0]);
            await EnterAcceptanceText(field, "M4 table note #kiem-tra-m4");
            var table = new
            {
                id = "m4-table",
                kind = "table",
                rows = new[]
                {
                    new[] { CellText(""), CellText("") },
                    new[] { CellText(""), CellText("") },
                },
            };
            Apply(new { type = "insert_at", id = field.Id,
                start = "M4 table note #kiem-tra-m4".Length, end = "M4 table note #kiem-tra-m4".Length,
                block = table, tail_id = "m4-tail" });
            Require(views.ContainsKey("m4-table") && views["m4-table"].Fields.Length == 4,
                "Table 2x2 inserted");
            Apply(new { type = "table_insert_row", id = "m4-table", after_row = 0 });
            Require(views["m4-table"].Fields.Length == 6, "Row inserted (3x2)");
            Apply(new { type = "replace", id = "m4-table",
                cell = new { row = 1, column = 1 }, start = 0, end = 0, text = "bí mật ô bảng" });
            Apply(new { type = "table_move_row", id = "m4-table", from = 0, to = 2 });
            Apply(new { type = "table_remove_row", id = "m4-table", row = 2 });
            Require(views["m4-table"].Fields.Length == 4, "Row moved and removed (2x2)");
            var tableText = views["m4-table"].Fields
                .FirstOrDefault(f => f.Cell?.Row == 0 && f.Cell?.Column == 1);
            Require(tableText is not null && ReadText(tableText) == "bí mật ô bảng",
                "Cell content follows structural change");
            passed.Add("Table insert, row ops, cell edit and move");

            // 2. Tag inline + Tag Browser.
            var tags = offline!.Call<TagCountDto[]>(new { type = "tags_list" });
            Require(tags.Any(tag => tag.Tag == "kiem-tra-m4"), "Tag extracted to note_tags");
            for (var attempt = 0; TagsSection.Visibility == Visibility.Collapsed && attempt < 100; attempt++)
                await Task.Delay(25);
            Require(TagsSection.Visibility == Visibility.Visible && TagList.Items.Count > 0,
                "The tag browser appears after editing a note with its first tag");
            Require(offline.Call<NoteItem[]>(new { type = "find", query = "#kiem-tra-m4" })
                .Any(item => item.Id == note.Id), "Find by #tag");
            passed.Add("Inline tag, tag browser and #tag search");

            // 3. Smart Folder.
            var smart = offline.Call<string>(new
            {
                type = "create_smart_folder",
                name = "M4 Smart",
                query = "{\"tag\":\"kiem-tra-m4\"}",
            });
            Require(offline.Call<NoteItem[]>(new { type = "smart_folder_notes", id = smart })
                .Any(item => item.Id == note.Id), "Smart folder matches tagged note");
            var invalid = false;
            try
            {
                offline.Call<string>(new { type = "create_smart_folder",
                    name = "x", query = "{\"tag\":123}" });
            }
            catch (InvalidOperationException) { invalid = true; }
            Require(invalid, "Invalid smart query rejected");
            passed.Add("Smart Folder create, evaluate and reject invalid DSL");
            GlobalSearch.Text = "";
            RefreshFolders("all");
            RefreshNotes();
            SetCurrent(null);
            SetCurrent(GetNote(note.Id));

            // Folder hierarchy is built from the persisted folder data.
            var parent = offline.Call<string>(new { type = "create_folder", name = "M4 folder" });
            var child = offline.Call<string>(new { type = "create_folder", name = "M4 child", parent });
            RefreshFolders("all");
            var parentIndex = Array.FindIndex(folders, folder => folder.Id == parent);
            Require(parentIndex >= 0 && parentIndex + 1 < folders.Length &&
                folders[parentIndex + 1] is { Depth: 1 } nested && nested.Id == child,
                "Child immediately follows its parent with one level of indentation");
            passed.Add("Nested folders in sidebar order");

            // 4. Locked Notes: khóa, scrub, mở bằng UI, khóa lại, gỡ bảo vệ.
            offline.Call(new { type = "lock_note", id = note.Id, passphrase = "m4-pass" });
            var locked = GetNote(note.Id);
            Require(locked.Locked && locked.Snippet.Length == 0, "Locked note scrubbed");
            Require(!offline.Call<NoteItem[]>(new { type = "find", query = "bi mat o bang" })
                .Any(item => item.Id == note.Id), "Locked table cell hidden from FTS");
            try
            {
                offline.Call<EditorSnapshot>(new { type = "open_note", id = note.Id });
                throw new Exception("open_note should fail on locked note");
            }
            catch (NoteLockedException) { }
            SetCurrent(locked);
            Require(LockScreen.Visibility == Visibility.Visible, "Lock screen shown");
            Require(LockPassphrase.IsEnabled, "Passphrase box ready");
            await UnlockWith("m4-pass");
            Require(IsLockedSession && LockScreen.Visibility == Visibility.Collapsed,
                "Unlocked session restores editor");
            Require(ReadText(views["m4-table"].Fields
                .First(f => f.Cell?.Row == 0 && f.Cell?.Column == 1)) == "bí mật ô bảng",
                "Unlocked table content readable");
            RelockClick(RelockButton, new RoutedEventArgs());
            Require(GetNote(note.Id).Locked, "Relocked from UI");
            SetCurrent(GetNote(note.Id));
            await UnlockWith("m4-pass");
            offline.Call(new { type = "lock_remove_protection", id = note.Id, passphrase = "m4-pass" });
            Require(!GetNote(note.Id).Locked, "Protection removed");
            Require(offline.Call<NoteItem[]>(new { type = "find", query = "bi mat o bang" })
                .Any(item => item.Id == note.Id), "FTS restored after protection removal");
            passed.Add("Locked Notes lock, scrub, unlock via lock screen, relock, remove protection");

            // 5. Export/Import Markdown round trip (có ảnh).
            var snapshot = offline.Call<EditorSnapshot>(new { type = "open_note", id = note.Id });
            var lastBlock = snapshot.Blocks[^1].Id;
            var png = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "M1", "pixel.png"));
            offline.Call<EditorUpdate>(new
            {
                type = "paste_image", revision = snapshot.Revision, id = lastBlock,
                start = 0, end = 0, png = Convert.ToBase64String(png),
            });
            var exportDir = Path.Combine(root, "export-m4");
            var path = offline.Call<string>(new
            {
                type = "export_note", id = note.Id, format = "markdown", dir = exportDir,
            });
            Require(File.Exists(path), "Markdown export written");
            Require(Directory.Exists(Path.Combine(exportDir, "attachments")), "Attachments folder exported");
            var imported = offline.Call<string[]>(new
            {
                type = "import_folder", path = exportDir, parent = (string?)null, format = "markdown",
            });
            Require(imported.Length == 1, "Import one note from markdown folder");
            var importedSnapshot = offline.Call<EditorSnapshot>(new { type = "open_note", id = imported[0] });
            Require(importedSnapshot.Blocks.Any(block => block.Kind == "table"),
                "Imported note keeps the table");
            Require(importedSnapshot.Blocks.Any(block => block.Kind == "image"),
                "Imported note keeps the image");
            passed.Add("Markdown export/import round trip with table and image folder");

            // 6. Grouped note list, search and clear.
            offline.Call(new { type = "set_pinned", id = note.Id, pinned = true });
            RefreshNotes();
            Require(NoteList.Items[0] is NoteRow { Note: { } first } && first.Id == note.Id && first.Pinned &&
                first.UpdatedDate is not null && (NoteList.SelectedItem as NoteRow)?.Note.Id == first.Id,
                "Pinned note appears first with its date and keeps selection");
            GlobalSearch.Text = "nevermatchingquery";
            RefreshNotes();
            Require(NoteList.Items.Count == 0 && EmptyNoteList.Visibility == Visibility.Visible &&
                GlobalSearch.IsEnabled, "Empty result keeps search available");
            GlobalSearch.Text = "";
            RefreshNotes();
            Require(GlobalSearch.Text.Length == 0 &&
                EmptyNoteList.Visibility == Visibility.Collapsed &&
                NoteList.SelectedItem is NoteRow selected && selected.Note.Id == note.Id,
                "Clear restores the list and the selected note");
            RefreshFolders(smart);
            GlobalSearch.Text = "nevermatchingquery";
            RefreshNotes();
            GlobalSearch.Text = "";
            RefreshNotes();
            var smartIds = offline.Call<NoteItem[]>(new { type = "smart_folder_notes", id = smart })
                .Select(item => item.Id).ToHashSet();
            Require(currentFolder?.Id == smart && smartIds.SetEquals(NoteList.Items.Cast<NoteRow>().Select(row => row.Note.Id)),
                "Clear restores the selected Smart Folder's filters");
            passed.Add("Single note list, pinned ordering, search and clear");

            await VerifyStableNoteList(parent);
            passed.Add("Autosave updates note rows in place and reorders after switching notes");
            await VerifyEditorUx(passed);
            RefreshFolders(parent);
            var direct = offline.Call<string>(new { type = "create_note", folder = parent });
            SetCurrent(GetNote(direct));
            RefreshNotes();
            DeleteFolder(folders.Single(folder => folder.Id == parent));
            Require(currentFolder?.Id == "inbox" && currentNote?.Id == direct && currentNote.FolderId == "inbox" &&
                folders.Single(folder => folder.Id == child).ParentId is null && folders.All(folder => folder.Id != parent),
                "Deleting the selected folder moves the open note into Inbox and shows the promoted child");
            GlobalSearch.Text = "nevermatchingquery";
            DeleteFolder(folders.Single(folder => folder.Id == smart));
            Require(currentFolder?.Id == "inbox" && currentNote?.Id == direct &&
                GlobalSearch.Text == "nevermatchingquery" && folders.All(folder => folder.Id != smart),
                "Deleting an unselected Smart Folder preserves the query and open note");
            passed.Add("Folder deletion through WinUI FFI preserves notes, hierarchy, query, and selection");
            await VerifyStartupWindowSize();
            passed.Add("Resized window dimensions persist without being overwritten by maximize or minimize");
            WriteM4Result(root, passed, null);
        }
        catch (Exception error)
        {
            WriteM4Result(root, passed, error.ToString());
        }
        finally
        {
            CloseSession();
            Application.Current.Exit();
        }
    }

    private async Task VerifyStableNoteList(string folderId)
    {
        RefreshFolders(folderId);
        CreateNote();
        var older = (NoteRow)NoteList.SelectedItem;
        await Task.Delay(25);
        CreateNote();
        var newer = (NoteRow)NoteList.SelectedItem;
        Require(ReferenceEquals(NoteList.Items[0], newer), "Newest note starts at the top");

        NoteList.SelectedItem = older;
        NoteList.UpdateLayout();
        var container = (ListViewItem)NoteList.ContainerFromItem(older);
        var template = (StackPanel)container.ContentTemplateRoot;
        var titleLabel = (TextBlock)((Grid)template.Children[0]).Children[0];
        var previewLabel = (TextBlock)template.Children[1];
        var source = NoteGroups.Source;
        foreach (var (title, text, preview) in new[]
        {
            ("Tiêu đề thứ nhất", "Tiêu đề thứ nhất", ""),
            ("Tiêu đề thứ hai", "Tiêu đề thứ hai\rĐoạn xem trước", "Đoạn xem trước"),
        })
        {
            var field = TextField(blockOrder[0]);
            await EnterAcceptanceText(field, text);
            var caret = Selection(field);
            for (var attempt = 0; older.Note.Title != title && attempt < 100; attempt++) await Task.Delay(25);
            Require(titleLabel.Text == title && previewLabel.Text == preview && GetNote(older.Note.Id) == older.Note,
                "An autosave updates the existing row's title and preview from storage");
            Require(ReferenceEquals(NoteGroups.Source, source) && ReferenceEquals(NoteList.Items[0], newer) &&
                ReferenceEquals(NoteList.Items[1], older) && ReferenceEquals(NoteList.SelectedItem, older) &&
                ReferenceEquals(NoteList.ContainerFromItem(older), container) &&
                Selection(field) == caret && field.Control.FocusState != FocusState.Unfocused,
                "Autosave preserves the list source, row order, selection and editor caret");
        }

        NoteList.SelectedItem = newer;
        Require(ReferenceEquals(NoteList.Items[0], older) && ReferenceEquals(NoteList.SelectedItem, newer),
            "Switching notes applies the saved timestamp and preserves the new selection");
    }

    private async Task VerifyStartupWindowSize()
    {
        var window = App.MainWindow?.AppWindow ?? throw new InvalidOperationException("Main window is missing");
        var presenter = (OverlappedPresenter)window.Presenter;
        var initialPhysical = window.Size;
        var initialSaved = StartupWindowSize.Load();
        window.Resize(new SizeInt32(initialPhysical.Width - 140, initialPhysical.Height - 110));
        for (var attempt = 0; StartupWindowSize.Load() == initialSaved && attempt < 100; attempt++)
            await Task.Delay(25);
        var saved = StartupWindowSize.Load();
        Require(saved.Width < initialSaved.Width && saved.Height < initialSaved.Height,
            "Resizing the editor window saves both dimensions");

        presenter.Maximize();
        await Task.Delay(600);
        Require(StartupWindowSize.Load() == saved, "Maximizing preserves the saved restored size");
        presenter.Minimize();
        await Task.Delay(600);
        Require(StartupWindowSize.Load() == saved, "Minimizing preserves the saved restored size");
        presenter.Restore();
    }

    private async Task VerifyEditorUx(List<string> passed)
    {
        RefreshFolders("inbox");
        CreateNote();
        var note = currentNote ?? throw new InvalidOperationException("Editor UX note missing.");
        var title = TextField(blockOrder[0]);
        Require(title.ParagraphStyle == "title", "New note starts with a visible Title field");
        await EnterAcceptanceText(title, "Tiêu đề 😀\rMột\rHai\rViệc cần làm\rSau bảng");
        Require(blockOrder.Count == 5 && title.Content.Text == "Tiêu đề 😀" &&
            TextField(blockOrder[1]).ParagraphStyle is null, "Title split creates Body and keeps Unicode");
        Require(GetNote(note.Id).Preview == "Một", "The list shows only the first body line");
        var first = TextField(blockOrder[1]);
        var second = TextField(blockOrder[2]);
        var checklist = TextField(blockOrder[3]);
        foreach (var item in new[] { first, second })
        {
            RestoreSelection(item, 0, 0);
            ApplyParagraphStyle("numbered");
        }
        var canvas = first.Canvas!;
        string MarkerText(Field item) => ((TextBlock)canvas.ListMarkers[item.Line!].Marker).Text;
        Require(MarkerText(first) == "1." && MarkerText(second) == "2." &&
            Selection(second) == (0, 0), "Numbered toolbar command sets markers and restores caret");
        RestoreSelection(first, 0, 0);
        ApplyParagraphStyle("bullet");
        Require(MarkerText(first) == "•" && MarkerText(second) == "1.",
            "Bullet resets the following numbered group");
        ApplyParagraphStyle("dashed");
        Require(MarkerText(first) == "–" && MarkerText(second) == "1." &&
            ReadTom(canvas.Box) == "Tiêu đề 😀\rMột\rHai\rViệc cần làm\rSau bảng",
            "List markers and padding do not occupy editable positions");
        History(false);
        History(false);
        Require(MarkerText(first) == "1." && MarkerText(second) == "2.", "Undo restores numbering");
        RestoreSelection(checklist, 0, 0);
        ApplyParagraphStyle("checklist");
        ToggleChecklist(checklist);
        Require(ChecklistButton.IsChecked == true && checklist.Line is { Checked: true }, "Checklist toolbar and checkbox state");
        var titleFormat = title.Control.Document.GetRange(title.Line!.TomStart, title.Line.TomEnd).CharacterFormat;
        var bodyFormat = first.Control.Document.GetRange(first.Line!.TomStart, first.Line.TomEnd).CharacterFormat;
        var checklistFormat = checklist.Control.Document.GetRange(checklist.Line!.TomStart, checklist.Line.TomEnd).CharacterFormat;
        Require(titleFormat.Bold == FormatEffect.On && titleFormat.Size > bodyFormat.Size &&
            bodyFormat.Size == checklistFormat.Size,
            $"Title is larger and bold, and body and list sizes match ({titleFormat.Size}, {titleFormat.Bold}, {bodyFormat.Size}, {checklistFormat.Size})");
        passed.Add("Title to Body, paragraph/list toolbar, numbering, checklist and undo");

        var after = TextField(blockOrder[^1]);
        RestoreSelection(after, 0, 0);
        InsertTableClick(TableMenuButton, new RoutedEventArgs());
        var table = blockOrder.Single(id => blockData[id].Kind == "table");
        Require(active?.Id == table && active.Cell == new Cell(0, 0), "Insert table focuses A1");
        var oldCell = FieldFor(table, new Cell(0, 1))!;
        await EnterAcceptanceText(oldCell, "Ô cũ có dấu 😀");
        RestoreSelection(oldCell, 0, 0);
        ApplyTableOperation("table_insert_row");
        Require(active?.Cell == new Cell(1, 1) && blockData[table].Rows!.Length == 3, "Add row focuses new cell");
        ApplyTableOperation("table_insert_column");
        Require(active?.Cell == new Cell(1, 2) && blockData[table].Rows![0].Length == 3, "Add column after last column focuses new cell");
        History(false);
        Require(blockData[table].Rows![0].Length == 2, "Undo removes just the added column");
        History(true);
        Require(blockData[table].Rows![0].Length == 3, "Redo restores the added column");
        await EnterAcceptanceText(FieldFor(table, new Cell(1, 2))!, "Ô mới 😀");
        SetCurrent(null);
        SetCurrent(GetNote(note.Id));
        var rows = blockData[table].Rows!;
        Require(rows.Length == 3 && rows[0][1].Text == "Ô cũ có dấu 😀" && rows[1][2].Text == "Ô mới 😀" &&
            blockData[blockOrder[0]].Style == "title" && CanvasProjectionMatchesCore(),
            "Reopen preserves table dimensions, Unicode and editor styles");
        var reopened = TextField(blockOrder[0]);
        for (var attempt = 0; !reopened.Control.IsLoaded && attempt < 100; attempt++) await Task.Delay(25);
        var reopenedFormat = reopened.Control.Document.GetRange(reopened.Line!.TomStart, reopened.Line.TomEnd).CharacterFormat;
        Require(reopened.Control.IsLoaded && reopenedFormat.Bold == FormatEffect.On && reopenedFormat.Size > bodyFormat.Size,
            $"Title stays large and bold after the reopened control loads ({reopenedFormat.Size}, {reopenedFormat.Bold})");
        passed.Add("Canvas table insertion, contextual row/column commands, focus, undo/redo and reopen");

        CreateNote();
        var legacy = TextField(blockOrder[0]);
        RestoreSelection(legacy, 0, 0);
        ApplyParagraphStyle("body");
        Apply(Replace(legacy, 0, 0, "Ghi chú cũ\nDòng đầu\nDòng sau"));
        var legacyStart = legacy.Line!.TomStart;
        var legacyTitle = legacy.Control.Document.GetRange(legacyStart, legacyStart + "Ghi chú cũ".Length).CharacterFormat;
        var legacyBody = legacy.Control.Document.GetRange(legacyStart + "Ghi chú cũ\n".Length, legacy.Line.TomEnd).CharacterFormat;
        Require(legacyTitle.Bold == FormatEffect.On && legacyTitle.Size > legacyBody.Size &&
            legacyBody.Size == bodyFormat.Size, "Only the first line of a legacy paragraph displays as the title");
        passed.Add("Legacy first-line title and normal body size");
    }

    private static object CellText(string text) =>
        new { text, marks = Array.Empty<object>() };

    private static void WriteM4Result(string root, List<string> passed, string? error)
    {
        TraceM4(root, $"result error={error ?? "none"} passed={passed.Count}");
        File.WriteAllText(Path.Combine(root, "m4-dev-acceptance.json"),
            JsonSerializer.Serialize(new { passed, error },
                new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void TraceM4(string root, string message)
    {
        try
        {
            File.AppendAllText(Path.Combine(root, "m4-dev-trace.log"),
                $"{DateTime.Now:HH:mm:ss.fff} {message}\n");
        }
        catch { }
    }
}
#endif
