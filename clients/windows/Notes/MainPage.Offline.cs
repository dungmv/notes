using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.System;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace Notes;

public sealed partial class MainPage
{
    internal static string? DataRootStatic;

    private OfflineSession? offline;
    private NoteItem? currentNote;
    private (string Id, bool Pinned, long? UpdatedAt)? noteOrderBeforeEditing;
    private NoteRowGroup[] displayedNoteGroups = [];
    private FolderItem? currentFolder;
    private FolderItem[] folders = [];
    private DispatcherQueueTimer? refreshTimer;
    private bool refreshing;
    private bool opening;
    private CancellationTokenSource? lifetime;
    private bool dialogOpen;
    private bool loadingImage;
    private string? dataRoot;
    private (Func<EditorUpdate> Call, bool Redo)? pending;
    private (string Id, Cell? Cell, int Start, int End, string Query)? lastMatch;
    private bool lockSupported;
    private string? lockedSessionNoteId;
    private DispatcherQueueTimer? autoLockTimer;
    private const int AutoLockMinutes = 5;
    private const double CompactLibraryWidth = 900;

    private bool ReadOnlyNote => currentNote?.Deleted != false || pending is not null;
    private bool IsComposing => libraryComposing;

    private async void InitializeEditor()
    {
#if DEBUG
        if (Environment.GetCommandLineArgs().Any(arg => arg is "--m0-verify" or "--m0-replay"))
        {
            DispatcherQueue.TryEnqueue(VerifyM0Replay);
            return;
        }
#endif
        if (offline is not null || opening) return;
        using var cancellation = new CancellationTokenSource();
        lifetime = cancellation;
        opening = true;
        try { await OpenOffline(cancellation.Token); }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            Report(error.Message);
#if DEBUG
            try { File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "startup-error.log"),
                $"{DateTime.Now:HH:mm:ss.fff} {error}\n"); }
            catch { }
#endif
        }
        catch (Exception) when (cancellation.IsCancellationRequested) { }
        finally
        {
            opening = false;
            lifetime = null;
        }
    }

    private async Task OpenOffline(CancellationToken cancellation)
    {
        var root = App.GetDataDirectory();
#if DEBUG
        var args = Environment.GetCommandLineArgs();
        var index = Array.IndexOf(args, "--data-dir");
        var verify = args.Contains("--verify-m1");
        var verifyM3 = args.Contains("--verify-m3");
        var verifyM4 = args.Contains("--verify-m4");
        var verifyNativeCanvas = args.Contains("--verify-native-library-canvas");
        var m2 = args.SingleOrDefault(arg => arg.StartsWith("--m2-", StringComparison.Ordinal));
        if ((verify || verifyM3 || verifyM4 || verifyNativeCanvas) &&
            (index < 0 || File.Exists(Path.Combine(root, "notes.sqlite3"))))
            throw new InvalidOperationException("--verify cần --data-dir trỏ tới thư mục thử nghiệm mới.");
        if (m2 is not null && (index < 0 || !File.Exists(Path.Combine(root, "notes.sqlite3"))))
            throw new InvalidOperationException("Nghiệm thu M2 cần --data-dir chứa fixture desktop.");
#endif
        var session = await Task.Run(async () =>
            OfflineSession.Open(root, await LocalDbKeyStore.LoadOrCreateAsync(root)), cancellation);
        if (cancellation.IsCancellationRequested)
        {
            session.Dispose();
            return;
        }
        offline = session;
        session.BeforeCall = FlushTyping;
        dataRoot = root;
        DataRootStatic = root;
        ChecklistSort.IsChecked = offline.Call<bool>(new WireObject { ["type"] = "checklist_sort" });
        lockSupported = offline.Call<LockStatusDto>(new WireObject { ["type"] = "lock_status" }).Supported;
        refreshTimer ??= DispatcherQueue.CreateTimer();
        refreshTimer.Interval = TimeSpan.FromMilliseconds(180);
        refreshTimer.IsRepeating = false;
        refreshTimer.Tick += RefreshTick;
        SetupAutoLock();
        RefreshFolders("all");
        RefreshNotes();
        SetCurrent(null);
        InitializeSync(root);
        GlobalSearch.Focus(FocusState.Programmatic);
#if DEBUG
        File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "startup-error.log"), $"{DateTime.Now:HH:mm:ss.fff} open-offline-done\n");
        if (verify) DispatcherQueue.TryEnqueue(() => _ = VerifyOffline(root));
        if (verifyM3) DispatcherQueue.TryEnqueue(() => _ = VerifyM3(root));
        if (verifyM4) DispatcherQueue.TryEnqueue(() => _ = VerifyM4(root));
        if (verifyNativeCanvas) DispatcherQueue.TryEnqueue(() => _ = VerifyLibraryCanvas(root));
        if (m2 is not null) DispatcherQueue.TryEnqueue(() => _ = VerifyM2(root, m2));
#endif
    }

    private void RefreshTick(DispatcherQueueTimer timer, object args) => Run(RefreshNotes);

    internal void CloseSession()
    {
        FlushTyping();
        ReleaseLibraryCanvas();
        lifetime?.Cancel();
        if (refreshTimer is not null)
        {
            refreshTimer.Stop();
            refreshTimer.Tick -= RefreshTick;
            refreshTimer = null;
        }
        CloseSync();
        offline?.Dispose();
        offline = null;
    }

    private void RefreshFolders(string id)
    {
        var stored = offline!.Call<FolderItem[]>(new WireObject { ["type"] = "folders" });
        var byParent = stored.OrderBy(folder => folder.Kind == "normal").ToLookup(folder => folder.ParentId);
        folders = OrderFolders(byParent, null, 0).ToArray();
        currentFolder = folders.FirstOrDefault(folder => folder.Id == id) ?? folders[0];
        refreshing = true;
        try
        {
            Folders.ItemsSource = folders;
            Folders.SelectedItem = currentFolder;
        }
        finally { refreshing = false; }
        UpdateNewNoteAvailability();
    }

    private static IEnumerable<FolderItem> OrderFolders(ILookup<string?, FolderItem> byParent, string? parent, int depth)
    {
        foreach (var folder in byParent[parent])
        {
            yield return folder with { Depth = depth };
            foreach (var child in OrderFolders(byParent, folder.Id, depth + 1))
                yield return child;
        }
    }

    private void LibrarySizeChanged(object sender, SizeChangedEventArgs args)
    {
        var compact = args.NewSize.Width < CompactLibraryWidth;
        var mode = compact ? SplitViewDisplayMode.Overlay : SplitViewDisplayMode.Inline;
        if (LibraryLayout.DisplayMode == mode) return;
        LibraryLayout.DisplayMode = mode;
        LibraryLayout.IsPaneOpen = !compact;
        FolderToggle.Visibility = CompactFolderBackdrop.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
    }

    private void FolderToggleClick(object sender, RoutedEventArgs args)
    {
        LibraryLayout.IsPaneOpen = true;
        if (Folders.SelectedItem is { } folder && Folders.ContainerFromItem(folder) is ListViewItem selected)
            selected.Focus(FocusState.Programmatic);
        else
            Folders.Focus(FocusState.Programmatic);
    }

    private void CloseCompactFolders()
    {
        if (LibraryLayout.DisplayMode != SplitViewDisplayMode.Overlay || !LibraryLayout.IsPaneOpen) return;
        LibraryLayout.IsPaneOpen = false;
        GlobalSearch.Focus(FocusState.Programmatic);
    }

    private void UpdateNewNoteAvailability()
    {
        NewNoteButton.IsEnabled = currentFolder is not null &&
            (currentFolder.Kind != "trash" || GlobalSearch.Text.Trim().Length > 0);
    }

    private void RefreshNotes()
    {
        if (offline is null || currentFolder is null) return;
        var query = GlobalSearch.Text.Trim();
        var notes = query.Length == 0
            ? offline.Call<NoteItem[]>(new WireObject { ["type"] = "notes", ["folder"] = currentFolder.Id })
            : offline.Call<NoteItem[]>(new WireObject { ["type"] = "find", ["query"] = query });
        refreshing = true;
        try
        {
            var today = DateTime.Today;
            var rows = displayedNoteGroups.SelectMany(group => group).ToDictionary(row => row.Note.Id);
            var groups = notes.Select(note => (Note: note, SortTime: NoteSortTime(note)))
                .OrderByDescending(item => item.Note.Pinned)
                .ThenByDescending(item => item.SortTime)
                .ThenBy(item => item.Note.Id, StringComparer.Ordinal)
                .GroupBy(item => NoteGroup(item.Note.Pinned, item.SortTime, today), item =>
                {
                    var note = item.Note;
                    if (!rows.TryGetValue(note.Id, out var row)) return new NoteRow(note);
                    row.Update(note);
                    return row;
                }).Select(group => new NoteRowGroup(group)).ToArray();
            if (groups.Length != displayedNoteGroups.Length || !groups.Zip(displayedNoteGroups).All(pair =>
                pair.First.Key == pair.Second.Key && pair.First.SequenceEqual(pair.Second)))
            {
                displayedNoteGroups = groups;
                NoteGroups.Source = groups;
            }
            var selected = groups.SelectMany(group => group).FirstOrDefault(row => row.Note.Id == currentNote?.Id);
            if (!ReferenceEquals(NoteList.SelectedItem, selected)) NoteList.SelectedItem = selected;
            RefreshTags(query);
        }
        finally { refreshing = false; }
        EmptyNoteList.Text = query.Length == 0 ? "Chưa có ghi chú" : "Không tìm thấy ghi chú";
        EmptyNoteList.Visibility = notes.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateNewNoteAvailability();
        RefreshSyncOutbox();
    }

    private long? NoteSortTime(NoteItem note) =>
        noteOrderBeforeEditing is { } previous && previous.Id == note.Id && previous.Pinned == note.Pinned
            ? previous.UpdatedAt : note.UpdatedAt;

    private static string NoteGroup(bool pinned, long? timestamp, DateTime today)
    {
        if (pinned) return "Đã ghim";
        if (timestamp is null) return "Ghi chú";
        var updated = DateTimeOffset.FromUnixTimeMilliseconds(timestamp.Value).LocalDateTime;
        var daysAgo = (today - updated.Date).Days;
        return daysAgo switch
        {
            <= 0 => "Hôm nay",
            <= 7 => "7 ngày trước",
            <= 30 => "30 ngày trước",
            _ => updated.ToString("Y"),
        };
    }

    private void SetCurrent(NoteItem? note)
    {
        FlushTyping();
        if (pending is not null) return;
        if (note is not null && note.Id == currentNote?.Id && note.Deleted == currentNote.Deleted &&
            note.Locked == currentNote.Locked) return;
        if (currentNote is { } previousNote && CurrentLibrarySelection() is { } previousSelection)
            savedLibrarySelections[previousNote.Id] = previousSelection;
        if (lockedSessionNoteId is { } unlockedId)
            offline!.Call(new WireObject { ["type"] = "relock_note", ["id"] = unlockedId });
        if (note?.Id != currentNote?.Id) noteOrderBeforeEditing = null;
        currentNote = note;
        lastMatch = null;
        lockedSessionNoteId = null;
        if (note?.Locked == true)
        {
            ShowLockScreen(note);
            SetEditLock();
            Report();
            return;
        }
        HideLockScreen();
        var snapshot = note is null
            ? new EditorSnapshot(0, [])
            : offline!.Call<EditorSnapshot>(new WireObject { ["type"] = "open_note", ["id"] = note.Id });
        ShowSnapshot(snapshot);
        if (libraryCanvas != 0)
        {
            if (note is null || !savedLibrarySelections.TryGetValue(note.Id, out var bookmark) ||
                !RestoreLibrarySelection(bookmark))
                NativeRichEditHost.SetFocus(libraryEditor);
        }
        SetEditLock();
        Report();
    }

    private static int ClampCaret(string text, int offset)
    {
        offset = Math.Min(offset, text.Length);
        return offset < text.Length && char.IsLowSurrogate(text[offset]) ? offset - 1 : offset;
    }

    private void FolderChanged(object sender, SelectionChangedEventArgs args)
    {
        if (refreshing || offline is null || Folders.SelectedItem is not FolderItem selected) return;
        Run(() =>
        {
            if (selected.Id == currentFolder?.Id) return;
            if (!TryCloseEditor())
            {
                refreshing = true;
                try { Folders.SelectedItem = currentFolder; }
                finally { refreshing = false; }
                return;
            }
            currentFolder = selected;
            GlobalSearch.Text = "";
            SetCurrent(null);
            RefreshNotes();
            CloseCompactFolders();
        });
    }

    private void SearchChanged(object sender, TextChangedEventArgs args)
    {
        if (offline is null) return;
        refreshTimer?.Stop();
        refreshTimer?.Start();
    }

    private void NoteChanged(object sender, SelectionChangedEventArgs args)
    {
        if (refreshing || offline is null || NoteList.SelectedItem is not NoteRow selected) return;
        Run(() =>
        {
            if (TryCloseEditor())
            {
                var needsSort = noteOrderBeforeEditing is not null;
                SetCurrent(selected.Note);
                if (needsSort) RefreshNotes();
            }
            else RefreshNotes();
        });
    }

    private void NoteContainerChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.InRecycleQueue)
        {
            args.ItemContainer.ContextFlyout = null;
            return;
        }

        var row = (NoteRow)args.Item;
        var menu = new MenuFlyout();
        menu.Opening += (_, _) =>
        {
            menu.Items.Clear();
            var note = row.Note;
            if (!note.Deleted)
            {
                AddMenuCommand(menu, note.Pinned ? "Bỏ ghim" : "Ghim", (_, _) => Run(() => ToggleNotePin(note)));
                if (!note.Locked)
                    AddMenuCommand(menu, "Sửa tag", async (_, _) => await EditNoteTags(note));
            }
            if (note.Locked)
            {
                if (lockedSessionNoteId == note.Id)
                    AddMenuCommand(menu, "Khóa lại", (_, _) => Run(() =>
                    {
                        if (TryCloseEditor()) LockAllLocked();
                    }));
                else
                    AddMenuCommand(menu, "Mở khóa ghi chú", (_, _) => Run(() => FocusNoteUnlock(note)));
            }
            else if (!note.Deleted)
            {
                AddMenuCommand(menu, "Khóa ghi chú", async (_, _) => await LockNote(note));
            }
            if (!note.Deleted)
                AddMenuCommand(menu, "Di chuyển", async (_, _) => await MoveNote(note));
            if (!note.Locked)
                AddMenuCommand(menu, "Xuất ghi chú", async (_, _) => await ExportNote(note));
            if (menu.Items.Count > 0) menu.Items.Add(new MenuFlyoutSeparator());
            AddMenuCommand(menu, note.Deleted ? "Khôi phục" : "Xóa",
                (_, _) => Run(() => ToggleNoteDeletion(note)));
        };
        args.ItemContainer.ContextFlyout = menu;
    }

    private void ToggleNotePin(NoteItem note)
    {
        if (offline is null || !TryCloseEditor()) return;
        offline.Call(new WireObject { ["type"] = "set_pinned", ["id"] = note.Id, ["pinned"] = !note.Pinned });
        if (currentNote?.Id == note.Id)
        {
            currentNote = GetNote(note.Id);
            if (noteOrderBeforeEditing?.Id == note.Id) noteOrderBeforeEditing = null;
        }
        RefreshNotes();
    }

    private void FocusNoteUnlock(NoteItem note)
    {
        if (!TryCloseEditor()) return;
        SetCurrent(note);
        RefreshNotes();
        LockPassphrase.Focus(FocusState.Programmatic);
    }

    private void FolderContainerChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.InRecycleQueue)
        {
            args.ItemContainer.ContextFlyout = null;
            return;
        }

        var folder = (FolderItem)args.Item;
        var menu = new MenuFlyout();
        AddMenuCommand(menu, "Thư mục mới", CreateFolderClick);
        if (folder.Kind == "normal" && !folder.IsSmartFolder)
            AddMenuCommand(menu, "Thư mục con mới", async (_, _) => await EditFolderName(parent: folder));
        AddMenuCommand(menu, "Smart Folder mới", CreateSmartFolderClick);
        if (folder.Kind == "normal")
        {
            AddMenuCommand(menu, "Đổi tên", async (_, _) => await EditFolderName(folder));
            menu.Items.Add(new MenuFlyoutSeparator());
            AddMenuCommand(menu, "Xóa thư mục", async (_, _) => await ConfirmFolderDeletion(folder));
        }
        args.ItemContainer.ContextFlyout = menu;
    }

    private static void AddMenuCommand(MenuFlyout menu, string text, RoutedEventHandler handler)
    {
        var item = new MenuFlyoutItem { Text = text };
        item.Click += handler;
        menu.Items.Add(item);
    }

    private async void CreateFolderClick(object sender, RoutedEventArgs args) => await EditFolderName();

    private async Task EditFolderName(FolderItem? folder = null, FolderItem? parent = null)
    {
        if (offline is null || !TryCloseEditor()) return;
        await RunDialog(async () =>
        {
            var input = new TextBox { Header = "Tên thư mục", Text = folder?.Name ?? "", MaxLength = 160 };
            var title = folder is not null ? "Đổi tên thư mục" : parent is not null ? "Thư mục con mới" : "Thư mục mới";
            var dialog = Dialog(title, input, "Lưu");
            input.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = input.Text.Trim().Length > 0;
            dialog.IsPrimaryButtonEnabled = input.Text.Trim().Length > 0;
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            if (folder is null)
            {
                var id = offline.Call<string>(new WireObject { ["type"] = "create_folder", ["name"] = input.Text, ["parent"] = parent?.Id });
                GlobalSearch.Text = "";
                SetCurrent(null);
                RefreshFolders(id);
                CloseCompactFolders();
            }
            else
            {
                offline.Call(new WireObject { ["type"] = "rename_folder", ["id"] = folder.Id, ["name"] = input.Text });
                RefreshFolders(currentFolder!.Id);
            }
            RefreshNotes();
        });
    }

    private async Task ConfirmFolderDeletion(FolderItem folder)
    {
        if (offline is null || !TryCloseEditor()) return;
        await RunDialog(async () =>
        {
            var consequence = folder.IsSmartFolder
                ? "Bộ lọc này sẽ bị gỡ khỏi sidebar. Ghi chú giữ nguyên."
                : "Ghi chú trực tiếp sẽ chuyển về Hộp thư. Thư mục con sẽ được đưa lên một cấp.";
            var description = new TextBlock { Text = consequence, TextWrapping = TextWrapping.Wrap };
            var dialog = Dialog($"Xóa “{folder.DisplayName}”?", description, "Xóa thư mục");
            dialog.DefaultButton = ContentDialogButton.Close;
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                DeleteFolder(folder);
        });
    }

    private void DeleteFolder(FolderItem folder)
    {
        offline!.Call(new WireObject { ["type"] = "delete_folder", ["id"] = folder.Id });
        var wasSelected = currentFolder?.Id == folder.Id;
        if (wasSelected) GlobalSearch.Text = "";
        RefreshFolders(wasSelected ? (folder.IsSmartFolder ? "all" : "inbox") : currentFolder!.Id);
        if (currentNote is not null) currentNote = GetNote(currentNote.Id);
        RefreshNotes();
    }

    private void CreateNoteClick(object sender, RoutedEventArgs args) => Run(CreateNote);

    private void CreateNote()
    {
        if (offline is null || currentFolder is null || !TryCloseEditor()) return;
        var folder = !currentFolder.IsSmartFolder && currentFolder.Kind is "normal" or "inbox"
            ? currentFolder.Id : "inbox";
        var id = offline.Call<string>(new WireObject { ["type"] = "create_note", ["folder"] = folder });
        if (currentFolder.Kind == "trash") RefreshFolders("all");
        GlobalSearch.Text = "";
        SetCurrent(GetNote(id));
        RefreshNotes();
        FocusEditor();
    }

    private NoteItem GetNote(string id) => offline!.Call<NoteItem>(new WireObject { ["type"] = "note", ["id"] = id });

    private async Task MoveNote(NoteItem note)
    {
        if (offline is null || note.Deleted || !TryCloseEditor()) return;
        await RunDialog(async () =>
        {
            var list = new ComboBox
            {
                Header = "Thư mục đích",
                ItemsSource = folders.Where(folder => !folder.IsSmartFolder && folder.Kind is "normal" or "inbox").ToArray(),
                SelectedIndex = 0,
            };
            if (await Dialog("Di chuyển ghi chú", list, "Di chuyển").ShowAsync() != ContentDialogResult.Primary ||
                list.SelectedItem is not FolderItem target) return;
            offline.Call(new WireObject { ["type"] = "move_note", ["id"] = note.Id, ["folder"] = target.Id });
            if (currentNote?.Id == note.Id)
            {
                GlobalSearch.Text = "";
                RefreshFolders(target.Id);
                currentNote = GetNote(note.Id);
            }
            RefreshNotes();
            Report();
        });
    }

    private void ToggleNoteDeletion(NoteItem note)
    {
        if (offline is null || !TryCloseEditor()) return;
        offline.Call(new WireObject { ["type"] = "set_deleted", ["id"] = note.Id, ["deleted"] = !note.Deleted });
        if (currentNote?.Id == note.Id) SetCurrent(null);
        RefreshNotes();
    }

    private void ChecklistSortClick(object sender, RoutedEventArgs args) => Run(() =>
    {
        var enabled = ChecklistSort.IsChecked == true;
        if (offline is null || !TryCloseEditor())
        {
            ChecklistSort.IsChecked = !enabled;
            return;
        }
        try { offline.Call(new WireObject { ["type"] = "set_checklist_sort", ["enabled"] = enabled }); }
        catch
        {
            ChecklistSort.IsChecked = !enabled;
            throw;
        }
        ArrangeBlocks();
    });

    private void ArrangeBlocks()
    {
        if (libraryCanvas != 0) TryProjectLibraryCanvas();
    }

    private void SetEditLock()
    {
        SetLibraryEditLock();
        foreach (var control in EditActions.Children.OfType<Control>())
            control.IsEnabled = !ReadOnlyNote;
        UpdateEditorCommands();
        RetryButton.Visibility = pending is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Commit(Func<EditorUpdate> call, bool redo = false)
    {
        if (pending is not null) throw new InvalidOperationException("Hãy thử lưu lại thay đổi đang chờ.");
        Status.Text = "Đang lưu…";
        EditorUpdate update;
        try
        {
#if DEBUG
            // Chèn lỗi nghiệm thu M2: từ M4-W.1 kho luôn mã hóa SQLCipher nên
            // trigger chèn lỗi trong kho dạng rõ mất khi fixture chuyển đổi;
            // marker file giữ nguyên ngữ nghĩa "ghi bị từ chối thật" cho ca
            // retry mà không cần tool mở kho mã hóa.
            if (dataRoot is not null && File.Exists(Path.Combine(dataRoot, "m2-hold-failures")))
                throw new IOException("M2 fixture: writes held by marker file.");
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            update = call();
#if DEBUG
            acceptanceAcks?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
#endif
        }
        catch (HistoryConflictException) { throw; }
        catch (Exception error)
        {
            pending = (call, redo);
            SetEditLock();
            throw new InvalidOperationException($"Chưa lưu. {error.Message}", error);
        }
        Project(update, redo);
        ScheduleSyncAfterCommit();
    }

    private void RetryClick(object sender, RoutedEventArgs args) => Run(() =>
    {
        if (pending is not { } retry) return;
        pending = null;
        Commit(retry.Call, retry.Redo);
        SetEditLock();
    });

    internal bool TryCloseEditor()
    {
        FlushTyping();
        if (offline is null) return true;
        if (pending is not null || loadingImage || IsComposing)
        {
            Report(pending is not null ? "Hãy thử lưu lại trước khi rời ghi chú."
                : loadingImage ? "Đang đọc ảnh từ clipboard…" : "Hãy kết thúc nhập liệu trước khi rời ghi chú.");
            return false;
        }
        return true;
    }

    private void FormatClick(object sender, RoutedEventArgs args) =>
        Run(() => Format((string)((Button)sender).Tag));

    private void Format(string style) => FormatLibrarySelection(style);

    private sealed record EditorCommandPoint(string Id, Cell? Cell);

    private EditorCommandPoint? GetEditorCommandPoint() =>
        CurrentLibrarySelection()?.Active is { } point ? new(point.Id, point.Cell) : null;

    private void UpdateEditorCommands()
    {
        var point = GetEditorCommandPoint();
        var block = point is not null && blockData.TryGetValue(point.Id, out var selected) ? selected : null;
        var editable = !ReadOnlyNote && block is not null && !IsComposing;
        var paragraph = editable && point!.Cell is null && block!.Content is not null;
        ParagraphMenuButton.IsEnabled = paragraph;
        ListMenuButton.IsEnabled = paragraph;
        ChecklistButton.IsEnabled = paragraph;
        ChecklistButton.IsChecked = paragraph && block!.Kind == "checklist";
        TableMenuButton.IsEnabled = editable;
    }

    private void EditorMenuOpening(object sender, object args)
    {
        libraryMenuOpen = true;
        PlaceLibraryCanvas();
        var menu = (MenuFlyout)sender;
        var point = GetEditorCommandPoint();
        var block = point is not null && blockData.TryGetValue(point.Id, out var selected) ? selected : null;
        var selectedStyle = block?.Style ?? "body";
        var cell = point?.Cell;
        var rows = block?.Rows;
        foreach (var item in menu.Items.OfType<MenuFlyoutItem>())
        {
            if (item is ToggleMenuFlyoutItem toggle)
            {
                toggle.IsChecked = block?.Kind != "checklist" && Equals(item.Tag, selectedStyle);
                continue;
            }
            var inCell = cell is not null && rows is not null;
            item.Visibility = (item.Tag is null ? !inCell : inCell) ? Visibility.Visible : Visibility.Collapsed;
            item.IsEnabled = !ReadOnlyNote && !IsComposing && (item.Tag is string code
                ? inCell && CanApplyTableOperation(code, rows!, cell!)
                : block?.Content is not null);
        }
    }

    private void EditorMenuClosed(object sender, object args)
    {
        libraryMenuOpen = false;
        PlaceLibraryCanvas();
        var noteId = currentNote?.Id;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (currentNote?.Id == noteId && !ReadOnlyNote && XamlRoot is { } root &&
                FocusManager.GetFocusedElement(root) is Button button && ReferenceEquals(button.Flyout, sender))
                FocusEditor();
        });
    }

    private void StyleClick(object sender, RoutedEventArgs args) =>
        Run(() => ApplyParagraphStyle((string)((FrameworkElement)sender).Tag));

    private void ApplyParagraphStyle(string style) => StyleLibraryParagraphs(style);

    private bool HandleOfflineKeys(KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Escape && FindBar.Visibility == Visibility.Visible)
        {
            CloseFind();
            args.Handled = true;
            return true;
        }
        if (!IsDown(VirtualKey.Control) || IsComposing) return false;
        var shift = IsDown(VirtualKey.Shift);
        if (args.Key == VirtualKey.F)
        {
            OpenEditorFind(shift);
        }
        else if (args.Key == VirtualKey.N) Run(CreateNote);
        else return false;
        args.Handled = true;
        return true;
    }

    private void FindKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Enter) return;
        args.Handled = true;
        Run(FindNext);
    }

    private void FindClick(object sender, RoutedEventArgs args) => Run(FindNext);

    private void CloseFindClick(object sender, RoutedEventArgs args) => CloseFind();

    private void CloseFind()
    {
        FindBar.Visibility = Visibility.Collapsed;
        lastMatch = null;
        FocusEditor();
    }

    private void FocusEditor()
    {
        if (libraryEditor != 0) NativeRichEditHost.SetFocus(libraryEditor);
    }

    private void OpenEditorFind(bool global)
    {
        if (global || currentNote is null) GlobalSearch.Focus(FocusState.Programmatic);
        else
        {
            FindBar.Visibility = Visibility.Visible;
            FindQuery.Focus(FocusState.Programmatic);
            FindQuery.SelectAll();
        }
    }

    private void FindNext()
    {
        var query = FindQuery.Text.Trim();
        if (offline is not null && query.Length != 0) FindLibraryNext(query);
    }

    private void LinkClick(object sender, RoutedEventArgs args) => HandleLibraryShortcut("-K");

    private async Task ShowLinkPicker(string blockId, int start, int end)
    {
        if (offline is not { } session || currentNote is not { } note) return;
        var expected = revision;
        await RunDialog(async () =>
        {
            var text = new TextBox { PlaceholderText = "Tìm ghi chú đích" };
            var targets = new ListView { MaxHeight = 230 };
            var label = new TextBox { PlaceholderText = "Nhãn tùy chỉnh (không bắt buộc)" };
            var content = new StackPanel { Spacing = 8, Children = { text, targets, label } };
            var dialog = Dialog("Chèn liên kết ghi chú", content, "Chèn");
            void Filter()
            {
                var query = text.Text.Trim();
                var notes = query.Length == 0
                    ? session.Call<NoteItem[]>(new WireObject { ["type"] = "notes", ["folder"] = "all" })
                    : session.Call<NoteItem[]>(new WireObject { ["type"] = "find", ["query"] = query });
                targets.ItemsSource = notes.Where(item => item.Id != note.Id).ToArray();
                targets.SelectedIndex = targets.Items.Count > 0 ? 0 : -1;
                dialog.IsPrimaryButtonEnabled = targets.SelectedIndex >= 0;
            }
            Filter();
            text.TextChanged += (_, _) => Run(Filter);
            targets.SelectionChanged += (_, _) => dialog.IsPrimaryButtonEnabled = targets.SelectedIndex >= 0;
            text.KeyDown += (_, args) =>
            {
                if (args.Key is not (VirtualKey.Down or VirtualKey.Up) || targets.Items.Count == 0) return;
                var step = args.Key == VirtualKey.Down ? 1 : -1;
                targets.SelectedIndex = Math.Clamp(targets.SelectedIndex + step, 0, targets.Items.Count - 1);
                targets.ScrollIntoView(targets.SelectedItem);
                args.Handled = true;
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary || targets.SelectedItem is not NoteItem target) return;
            if (offline != session || currentNote?.Id != note.Id || expected != revision || ReadOnlyNote) return;
            InsertNoteLink(blockId, start, end, target, label.Text);
        });
    }

    private void InsertNoteLink(string blockId, int start, int end, NoteItem target, string? label)
    {
        var id = Guid.NewGuid().ToString("N");
        var tail = Guid.NewGuid().ToString("N");
        var operation = new WireObject { ["type"] = "insert_at", ["id"] = blockId, ["start"] = start, ["end"] = end,
            ["tail_id"] = tail, ["block"] = new WireObject { ["id"] = id, ["kind"] = "note_link", ["note_id"] = target.Id,
                ["label"] = string.IsNullOrWhiteSpace(label) ? null : label.Trim() } };
        ApplyLibraryCommand(operation, tail);
    }

    private void OpenLinkedNote(string id)
    {
        if (!TryCloseEditor()) return;
        var next = GetNote(id);
        if (next.Deleted)
        {
            Report("Ghi chú đích đã bị xóa.");
            return;
        }
        GlobalSearch.Text = "";
        RefreshFolders(next.FolderId);
        SetCurrent(next);
        RefreshNotes();
    }

    // ---- Tổ chức nâng cao: bảng, tag và Smart Folders (M4-W.4) ----

    private void InsertTableClick(object sender, RoutedEventArgs args)
    {
        if (offline is null || currentNote is null || GetEditorCommandPoint() is not { } point ||
            ReadOnlyNote || IsComposing) return;
        if (point.Cell is not null)
        {
            Report("Đang ở trong ô bảng rồi.");
            return;
        }
        if (CurrentLibrarySelection() is not { } selection || selection.Anchor.Id != point.Id ||
            selection.Anchor.Cell is not null || blockData[point.Id].Content is null) return;
        var start = Math.Min(selection.Anchor.Offset, selection.Active.Offset);
        var end = Math.Max(selection.Anchor.Offset, selection.Active.Offset);
        var tableId = Guid.NewGuid().ToString("N");
        var table = new WireObject
        {
            ["id"] = tableId,
            ["kind"] = "table",
            ["rows"] = new[]
            {
                new[] { new RichText("", []), new RichText("", []) },
                new[] { new RichText("", []), new RichText("", []) },
            },
        };
        Run(() =>
        {
            var operation = new WireObject { ["type"] = "insert_at", ["id"] = point.Id, ["start"] = start, ["end"] = end, ["block"] = table, ["tail_id"] = Guid.NewGuid().ToString("N") };
            ApplyLibraryCommand(operation, tableId, new(0, 0));
        });
    }

    private void TableOpClick(object sender, RoutedEventArgs args) =>
        Run(() => ApplyTableOperation((string)((FrameworkElement)sender).Tag));

    private static bool CanApplyTableOperation(string code, RichText[][] rows, Cell cell) =>
        cell.Row >= 0 && cell.Row < rows.Length && cell.Column >= 0 && cell.Column < rows[cell.Row].Length &&
        (code switch
        {
            "table_insert_row" or "table_insert_column" => true,
            "table_remove_row" => rows.Length > 1,
            "table_remove_column" => rows[cell.Row].Length > 1,
            "table_move_row_up" => cell.Row > 0,
            "table_move_row_down" => cell.Row + 1 < rows.Length,
            "table_move_column_left" => cell.Column > 0,
            "table_move_column_right" => cell.Column + 1 < rows[cell.Row].Length,
            _ => false,
        });

    private void ApplyTableOperation(string code, EditorCommandPoint? field = null)
    {
        field ??= GetEditorCommandPoint();
        if (offline is null || field?.Cell is not { } cell || ReadOnlyNote || IsComposing ||
            !blockData.TryGetValue(field.Id, out var block) || block.Rows is not { } rows ||
            !CanApplyTableOperation(code, rows, cell)) return;
        object operation = code switch
        {
            "table_insert_row" => new WireObject { ["type"] = code, ["id"] = field.Id, ["after_row"] = (int?)cell.Row },
            "table_remove_row" => new WireObject { ["type"] = code, ["id"] = field.Id, ["row"] = cell.Row },
            "table_insert_column" => new WireObject { ["type"] = code, ["id"] = field.Id, ["after_column"] = (int?)cell.Column },
            "table_remove_column" => new WireObject { ["type"] = code, ["id"] = field.Id, ["column"] = cell.Column },
            "table_move_row_up" =>
                new WireObject { ["type"] = "table_move_row", ["id"] = field.Id, ["from"] = cell.Row, ["to"] = cell.Row - 1 },
            "table_move_row_down" =>
                new WireObject { ["type"] = "table_move_row", ["id"] = field.Id, ["from"] = cell.Row, ["to"] = cell.Row + 1 },
            "table_move_column_left" =>
                new WireObject { ["type"] = "table_move_column", ["id"] = field.Id, ["from"] = cell.Column, ["to"] = cell.Column - 1 },
            "table_move_column_right" =>
                new WireObject { ["type"] = "table_move_column", ["id"] = field.Id, ["from"] = cell.Column, ["to"] = cell.Column + 1 },
            _ => throw new ArgumentOutOfRangeException(nameof(code)),
        };
        var next = code switch
            {
                "table_insert_row" or "table_move_row_down" => cell with { Row = cell.Row + 1 },
                "table_insert_column" or "table_move_column_right" => cell with { Column = cell.Column + 1 },
                "table_move_row_up" => cell with { Row = cell.Row - 1 },
                "table_move_column_left" => cell with { Column = cell.Column - 1 },
                "table_remove_row" when cell.Row == rows.Length - 1 => cell with { Row = cell.Row - 1 },
                "table_remove_column" when cell.Column == rows[cell.Row].Length - 1 => cell with { Column = cell.Column - 1 },
                _ => cell,
            };
        ApplyLibraryCommand(operation, field.Id, next);
    }

    private async void CreateSmartFolderClick(object sender, RoutedEventArgs args)
    {
        if (offline is null || !TryCloseEditor()) return;
        await RunDialog(async () =>
        {
            var name = new TextBox { Header = "Tên Smart Folder", MaxLength = 160 };
            var tag = new TextBox { Header = "Tag (không cần #)", PlaceholderText = "cong-viec" };
            var checklist = new CheckBox { Content = "Có checklist" };
            var attachments = new CheckBox { Content = "Có đính kèm" };
            var panel = new StackPanel { Spacing = 12 };
            panel.Children.Add(name);
            panel.Children.Add(tag);
            panel.Children.Add(checklist);
            panel.Children.Add(attachments);
            var dialog = Dialog("Smart Folder mới", panel, "Tạo");
            var enabled = () => dialog.IsPrimaryButtonEnabled =
                name.Text.Trim().Length > 0 &&
                (tag.Text.Trim().Length > 0 || checklist.IsChecked == true || attachments.IsChecked == true);
            name.TextChanged += (_, _) => enabled();
            tag.TextChanged += (_, _) => enabled();
            checklist.Click += (_, _) => enabled();
            attachments.Click += (_, _) => enabled();
            dialog.IsPrimaryButtonEnabled = false;
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            var query = WireJson.Encode(new WireObject
            {
                ["tag"] = tag.Text.Trim() is { Length: > 0 } value ? value : null,
                ["has_checklist"] = checklist.IsChecked == true ? (bool?)true : null,
                ["has_attachments"] = attachments.IsChecked == true ? (bool?)true : null,
                ["folder"] = (string?)null,
            });
            var id = offline.Call<string>(new WireObject { ["type"] = "create_smart_folder", ["name"] = name.Text, ["query"] = query });
            GlobalSearch.Text = "";
            RefreshFolders(id);
            SetCurrent(null);
            RefreshNotes();
            CloseCompactFolders();
            Report("Đã tạo Smart Folder.");
        });
    }

    internal sealed record EditableTags(ulong Revision, string[] Tags);

    private async Task EditNoteTags(NoteItem note)
    {
        if (offline is null || note.Locked || note.Deleted || !TryCloseEditor()) return;
        await RunDialog(async () =>
        {
            var current = offline.Call<EditableTags>(new WireObject { ["type"] = "editable_note_tags", ["id"] = note.Id });
            var input = new TextBox
            {
                Header = "Tag cách nhau bằng dấu cách hoặc dấu phẩy",
                Text = string.Join(" ", current.Tags.Select(tag => $"#{tag}")),
                PlaceholderText = "#cong-viec #du-an",
                TextWrapping = TextWrapping.Wrap,
            };
            var dialog = Dialog("Sửa tag", input, "Lưu");
            EditorUpdate? update = null;
            dialog.PrimaryButtonClick += (_, args) =>
            {
                try
                {
                    update = offline.Call<EditorUpdate>(new WireObject
                    {
                        ["type"] = "set_note_tags", ["id"] = note.Id, ["revision"] = current.Revision, ["text"] = input.Text,
                    });
                }
                catch (InvalidOperationException error)
                {
                    args.Cancel = true;
                    input.Header = error.Message;
                    input.Focus(FocusState.Programmatic);
                }
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary || update is null) return;
            if (currentNote?.Id == note.Id) Project(update);
            RefreshNotes();
            Report("Đã lưu tag.");
        });
    }

    private void RefreshTags(string query)
    {
        var tags = offline!.Call<TagCountDto[]>(new WireObject { ["type"] = "tags_list" });
        if (TagList.ItemsSource is not TagCountDto[] displayed || !displayed.SequenceEqual(tags))
            TagList.ItemsSource = tags;
        TagList.SelectedItem = TagList.Items.Cast<TagCountDto>().FirstOrDefault(tag => query == $"#{tag.Tag}");
        TagsSection.Visibility = tags.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void TagChanged(object sender, SelectionChangedEventArgs args)
    {
        if (refreshing || offline is null || TagList.SelectedItem is not TagCountDto tag) return;
        GlobalSearch.Text = $"#{tag.Tag}";
        CloseCompactFolders();
        GlobalSearch.Focus(FocusState.Programmatic);
    }

    // ---- Import/Export (M4-W.5) ----

    private async Task<string?> PickFolderAsync()
    {
        var picker = new Windows.Storage.Pickers.FolderPicker
        {
            SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary,
        };
        picker.FileTypeFilter.Add("*");
        var window = App.MainWindow ?? throw new InvalidOperationException("Cửa sổ chưa sẵn sàng.");
        WinRT.Interop.InitializeWithWindow.Initialize(picker,
            WinRT.Interop.WindowNative.GetWindowHandle(window));
        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }

    private async Task ExportNote(NoteItem note)
    {
        if (offline is null || note.Locked || !TryCloseEditor()) return;
        await RunDialog(async () =>
        {
            var format = new ComboBox
            {
                Header = "Định dạng",
                ItemsSource = new[] { "Markdown", "HTML", "PDF" },
                SelectedIndex = 0,
            };
            if (await Dialog("Xuất ghi chú", format, "Xuất").ShowAsync() != ContentDialogResult.Primary)
                return;
            var dir = await PickFolderAsync();
            if (dir is null) return;
            var fmt = ((string)format.SelectedItem).ToLowerInvariant();
            var path = offline.Call<string>(new WireObject { ["type"] = "export_note", ["id"] = note.Id, ["format"] = fmt, ["dir"] = dir });
            Report($"Đã xuất: {path}");
        });
    }

    private async void ImportClick(object sender, RoutedEventArgs args)
    {
        if (offline is null || !TryCloseEditor()) return;
        SettingsFlyout.Hide();
        await RunDialog(async () =>
        {
            var format = new ComboBox
            {
                Header = "Nguồn",
                ItemsSource = new[] { "Markdown folder", "Apple Notes (HTML)" },
                SelectedIndex = 0,
            };
            if (await Dialog("Nhập ghi chú", format, "Nhập").ShowAsync() != ContentDialogResult.Primary)
                return;
            var dir = await PickFolderAsync();
            if (dir is null) return;
            var fmt = ((string)format.SelectedItem).StartsWith("Markdown") ? "markdown" : "apple_html";
            var count = offline.Call<string[]>(new WireObject { ["type"] = "import_folder", ["path"] = dir, ["parent"] = (string?)null, ["format"] = fmt });
            GlobalSearch.Text = "";
            RefreshFolders("all");
            RefreshNotes();
            Report($"Đã nhập {count.Length} ghi chú.");
        });
    }

    // ---- Locked Notes (M4-W.2) ----

    internal bool IsLockedSession => currentNote is not null && lockedSessionNoteId == currentNote.Id;

    private void ShowLockScreen(NoteItem note)
    {
        ShowSnapshot(new EditorSnapshot(0, []));
        LockScreen.Visibility = Visibility.Visible;
        LockTitle.Text = note.DisplayTitle;
        LockPassphrase.Password = "";
        LockPassphrase.IsEnabled = true;
        UnlockButton.IsEnabled = true;
        LockHint.Visibility = Visibility.Collapsed;
        LockHint.Text = "";
        try
        {
            if (offline!.Call<string?>(new WireObject { ["type"] = "lock_hint", ["id"] = note.Id }) is { Length: > 0 } hint)
            {
                LockHint.Text = $"Gợi ý: {hint}";
                LockHint.Visibility = Visibility.Visible;
            }
        }
        catch (Exception) { /* gợi ý chỉ mang tính phụ trợ */ }
        _ = ShowHelloUnlockAsync(note.Id);
        Report("Ghi chú đang khóa.");
    }

    private void HideLockScreen()
    {
        LockScreen.Visibility = Visibility.Collapsed;
        LockPassphrase.Password = "";
    }

    private async Task ShowHelloUnlockAsync(string noteId)
    {
        HelloUnlockButton.Visibility = Visibility.Collapsed;
        if (dataRoot is null) return;
        var remembered = await HelloUnlockStore.LoadAsync(dataRoot);
        if (remembered is not null && await HelloUnlock.IsAvailableAsync() &&
            currentNote?.Id == noteId && LockScreen.Visibility == Visibility.Visible)
            HelloUnlockButton.Visibility = Visibility.Visible;
    }

    private async Task LockNote(NoteItem note)
    {
        if (offline is null || note.Deleted || note.Locked || !TryCloseEditor()) return;
        if (!lockSupported)
        {
            Report("Kho dữ liệu chưa hỗ trợ khóa ghi chú (cần SQLCipher).");
            return;
        }
        await RunDialog(async () =>
        {
            var passphrase = new PasswordBox { Header = "Mật khẩu khóa" };
            var hint = new TextBox { Header = "Gợi ý (không bắt buộc)", MaxLength = 160 };
            var hello = new CheckBox { Content = "Cho phép mở nhanh bằng Windows Hello",
                IsEnabled = await HelloUnlock.IsAvailableAsync() };
            var panel = new StackPanel { Spacing = 12 };
            panel.Children.Add(passphrase);
            panel.Children.Add(hint);
            panel.Children.Add(hello);
            var dialog = Dialog("Khóa ghi chú", panel, "Khóa");
            passphrase.PasswordChanged += (_, _) =>
                dialog.IsPrimaryButtonEnabled = passphrase.Password.Length > 0;
            dialog.IsPrimaryButtonEnabled = false;
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            offline.Call(new WireObject { ["type"] = "lock_note", ["id"] = note.Id, ["passphrase"] = passphrase.Password,
                ["hint"] = string.IsNullOrWhiteSpace(hint.Text) ? null : hint.Text.Trim() });
            try
            {
                if (hello.IsChecked == true && await HelloUnlock.IsAvailableAsync())
                    await HelloUnlockStore.SaveAsync(dataRoot!, passphrase.Password);
                else
                    await HelloUnlockStore.DeleteAsync(dataRoot!);
            }
            finally
            {
                if (currentNote?.Id == note.Id) SetCurrent(GetNote(note.Id));
                RefreshNotes();
            }
            Report("Ghi chú đã được khóa.");
        });
    }

    private async void UnlockClick(object sender, RoutedEventArgs args) =>
        await UnlockWith(LockPassphrase.Password);

    private async void HelloUnlockClick(object sender, RoutedEventArgs args)
    {
        if (dataRoot is null || currentNote is not { } note) return;
        if (!await HelloUnlock.ConsentAsync("Mở khóa ghi chú trong Notes"))
        {
            Report("Windows Hello không xác nhận được. Hãy dùng mật khẩu khóa.");
            return;
        }
        var passphrase = await HelloUnlockStore.LoadAsync(dataRoot);
        if (currentNote?.Id != note.Id || LockScreen.Visibility != Visibility.Visible) return;
        if (passphrase is null)
        {
            Report("Không đọc được mật khẩu đã nhớ cho Windows Hello.");
            return;
        }
        await UnlockWith(passphrase);
    }

    private async Task UnlockWith(string passphrase)
    {
        if (offline is null || currentNote is not { } note) return;
        if (passphrase.Length == 0)
        {
            Report("Nhập mật khẩu khóa.");
            return;
        }
        try
        {
            var snapshot = offline.Call<EditorSnapshot>(new WireObject { ["type"] = "unlock_note", ["id"] = note.Id, ["passphrase"] = passphrase });
            HideLockScreen();
            lockedSessionNoteId = note.Id;
            ShowSnapshot(snapshot);
            FocusEditor();
            Report("Ghi chú đã mở khóa cho phiên này.");
            ResetAutoLock();
        }
        catch (WrongPassphraseException error) { Report(error.Message); }
        catch (InvalidOperationException error) { Report(error.Message); }
        await Task.CompletedTask;
    }

    private void LockPassphraseKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Enter)
        {
            args.Handled = true;
            Run(() => _ = UnlockWith(LockPassphrase.Password));
        }
    }

    /// Khóa lại mọi phiên mở: bỏ NLK và plaintext khỏi bộ nhớ của core.
    internal void LockAllLocked()
    {
        if (offline is null || lockedSessionNoteId is null) return;
        var id = lockedSessionNoteId;
        offline.Call(new WireObject { ["type"] = "relock_note", ["id"] = id });
        lockedSessionNoteId = null;
        RefreshNotes();
        currentNote = null;
        SetCurrent(GetNote(id));
        Report("Đã khóa lại ghi chú.");
    }

    private void SetupAutoLock()
    {
        autoLockTimer ??= DispatcherQueue.CreateTimer();
        autoLockTimer.Interval = TimeSpan.FromMinutes(AutoLockMinutes);
        autoLockTimer.IsRepeating = false;
        autoLockTimer.Tick += (_, _) => DispatcherQueue.TryEnqueue(LockAllLocked);
        ResetAutoLock();
        // Ngủ máy (WM_POWERBROADCAST PBT_APMSUSPEND) và khóa phiên (WTS_SESSION_LOCK)
        // đều đến từ SessionLockMonitor để tránh phụ thuộc PowerManager của WinAppSDK.
        SessionLockMonitor.Start(() => DispatcherQueue.TryEnqueue(LockAllLocked));
    }

    internal void ResetAutoLock()
    {
        if (!IsLockedSession) return;
        autoLockTimer?.Stop();
        autoLockTimer?.Start();
    }

    private static async Task<string> EncodeClipboardPng(DataPackageView clipboard)
    {
        var reference = await clipboard.GetBitmapAsync();
        using var source = await reference.OpenReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(source);
        if ((ulong)decoder.PixelWidth * decoder.PixelHeight > 40_000_000)
            throw new InvalidOperationException("Ảnh quá lớn.");
        using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        using var output = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
        if (output.Size > 32 * 1024 * 1024) throw new InvalidOperationException("Ảnh vượt quá 32 MB.");
        using var reader = new DataReader(output.GetInputStreamAt(0));
        var bytes = new byte[(int)output.Size];
        await reader.LoadAsync((uint)bytes.Length);
        reader.ReadBytes(bytes);
        return Convert.ToBase64String(bytes);
    }

    private ContentDialog Dialog(string title, FrameworkElement content, string primary) => new()
    {
        XamlRoot = XamlRoot, Title = title, Content = content, PrimaryButtonText = primary,
        CloseButtonText = "Hủy", DefaultButton = ContentDialogButton.Primary,
    };

    private async Task RunDialog(Func<Task> action)
    {
        if (dialogOpen) return;
        dialogOpen = true;
        PlaceLibraryCanvas();
        try { await action(); }
        catch (Exception error) { Report(error.Message); }
        finally
        {
            dialogOpen = false;
            PlaceLibraryCanvas();
        }
    }
}

