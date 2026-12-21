using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;

namespace Notes;

public sealed partial class MainPage
{
    private sealed record LibrarySegment(string Id, Cell? Cell, string? Text)
    {
        internal bool Embed => Text is null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct NativeSpan(int Start, int End);
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct NativePoint(int X, int Y)
    {
        internal nint MousePosition => (nint)((Y & 0xffff) << 16 | X & 0xffff);
    }

    private enum CanvasCommand
    {
        Insert, Undo, Redo, DeleteForward, DeleteBackward, ImeStart, ImeCommit, ImeCancel, ImeTrace,
        Copy, Paste, SelectionChanged, Enter, SoftEnter, Tab, BackTab, Shortcut, Cut, OpenLink, ToggleChecklist,
        TablePointerMoved, TablePointerLeft, TablePointerReset,
        TableResizeHitTest, TableResizeStart, TableResizeMove, TableResizeEnd, TableResizeCancel,
    }
    private sealed record LibraryPoint(string Id, Cell? Cell, int Offset);
    private sealed record LibrarySelection(LibraryPoint Anchor, LibraryPoint Active);
    private sealed record LibraryHistory(LibrarySelection? Before, LibrarySelection? After);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool NativeEdit(CanvasCommand command, int anchor, int active, nint text);

#if DEBUG
    private static readonly bool libraryImeDiagnostics =
        Environment.GetCommandLineArgs().Contains("--native-library-telex-diagnostics");
#else
    private const bool libraryImeDiagnostics = false;
#endif
    private nint libraryModule;
    private nint libraryEditor;
    private nint libraryCanvas;
    private NativeEdit? libraryEditCallback;
    private LibrarySegment[] librarySegments = [];
    private NativeSpan[] librarySpans = [];
    private LibrarySelection? librarySelection;
    private bool libraryComposing;
    private bool libraryMenuOpen;
    private string? libraryLoadError;
    private readonly Stack<LibraryHistory> libraryUndo = [];
    private readonly Stack<LibraryHistory> libraryRedo = [];

    private bool TryProjectLibraryCanvas()
    {
        CancelTableResize();
        HideTableHover();
        if (currentNote is null || currentNote.Locked && !IsLockedSession ||
            blockOrder.Count == 0 || offline is null || App.MainWindow is not { } window)
            return false;
        try
        {
            if (libraryCanvas == 0)
            {
                libraryModule = NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, "msftedit.dll"));
                libraryEditor = NativeRichEditHost.CreateVisible(WinRT.Interop.WindowNative.GetWindowHandle(window));
                libraryEditCallback = ApplyLibraryCanvasEdit;
                libraryCanvas = CreateLibraryCanvas(libraryEditor, libraryEditCallback, libraryImeDiagnostics);
                if (libraryCanvas == 0)
                    throw new InvalidOperationException("Unable to attach the native library canvas.");
            }
            var bookmark = librarySelection ?? CurrentLibrarySelection();
            var marker = "notes-boundary-" + Guid.NewGuid().ToString("N");
            var (rtf, segments) = BuildLibraryRtf(marker);
            var spans = new NativeSpan[segments.Length];
            if (!LoadLibraryCanvas(libraryCanvas, rtf, rtf.Length, marker, segments.Length, spans))
                throw new InvalidOperationException("Could not map native canvas ranges to note blocks.");
            for (var index = 0; index < segments.Length; index++)
            {
                if (segments[index].Text is { } text && text.Length != spans[index].End - spans[index].Start)
                    throw new InvalidOperationException("Native canvas changed the UTF-16 length of a note block.");
            }
            librarySpans = spans;
            librarySegments = segments;
            librarySelection = null;
            if (bookmark is { } selection) RestoreLibrarySelection(selection, focus: false);
            UpdateLibraryTheme();
            SetLibraryEditLock();
            PlaceLibraryCanvas();
            return true;
        }
        catch (Exception error)
        {
            ReleaseLibraryCanvas();
            libraryLoadError = "Không mở được trình soạn thảo ghi chú.";
            try
            {
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "native-library-canvas.txt"), error + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return false;
        }
    }

    private bool TryPatchLibraryText(Block previous, Block current)
    {
        if (libraryComposing || previous.Content is not { Marks.Length: 0 } oldText ||
            current.Content is not { Marks.Length: 0 } newText || oldText.Text == newText.Text ||
            previous.Kind != current.Kind || previous.Style != current.Style ||
            previous.Depth != current.Depth || previous.Checked != current.Checked)
            return false;
        var index = Array.FindIndex(librarySegments, segment => segment.Id == previous.Id && segment.Cell is null);
        if (index < 0) return false;
        var (start, end, replacement) = Difference(oldText.Text, newText.Text);
        // Rich Edit treats line and cell separators as structural. Reproject those edits from the model.
        if (replacement.Any(char.IsControl) || oldText.Text.AsSpan(start, end - start).IndexOfAny('\r', '\n') >= 0)
            return false;
        var bookmark = librarySelection ?? CurrentLibrarySelection();
        if (!ReplaceLibraryText(libraryCanvas, index, start, end, replacement, librarySpans))
            return false;
        librarySegments[index] = librarySegments[index] with { Text = newText.Text };
        librarySelection = null;
        if (bookmark is { } selection) RestoreLibrarySelection(selection, focus: false);
        return true;
    }

    private (byte[] Rtf, LibrarySegment[] Segments) BuildLibraryRtf(string marker)
    {
        var dark = EditorSurface.ActualTheme == ElementTheme.Dark;
        var foreground = dark ? 255 : 0;
        var grid = dark ? 86 : 204;
        var rtf = new StringBuilder(@"{\rtf1\ansi\uc1\deff0{\fonttbl{\f0 Segoe UI;}{\f1 Consolas;}}")
            .Append(@"{\colortbl;\red").Append(foreground).Append(@"\green").Append(foreground)
            .Append(@"\blue").Append(foreground).Append(@";\red").Append(grid).Append(@"\green").Append(grid)
            .Append(@"\blue").Append(grid).Append(@";}\cf1\f0\fs24");
        var segments = new List<LibrarySegment>();
        var number = 0;
        void Boundary() => rtf.Append(@"{\v ").Append(marker).Append('}');
        void Content(Block block, Cell? cell, RichText text)
        {
            Boundary();
            var titleEnd = cell is null && block.Id == blockOrder[0] && block.Kind == "paragraph"
                ? text.Text.IndexOf('\n') : 0;
            AppendRtfText(rtf, text, titleEnd < 0 ? text.Text.Length : titleEnd);
            Boundary();
            segments.Add(new LibrarySegment(block.Id, cell, text.Text));
        }
        foreach (var id in LibraryDocumentOrder())
        {
            var block = blockData[id];
            number = block.Style == "numbered" ? number + 1 : 0;
            if (block.Rows is { } rows)
            {
                for (var row = 0; row < rows.Length; row++)
                {
                    rtf.Append(@"\trowd\trgaph").Append(TableCellPaddingTwips);
                    var right = 0;
                    for (var column = 0; column < rows[row].Length; column++)
                    {
                        right += TableColumnWidth(block, column);
                        rtf.Append(@"\clbrdrt\brdrs\brdrw15\brdrcf2\clbrdrl\brdrs\brdrw15\brdrcf2")
                            .Append(@"\clbrdrb\brdrs\brdrw15\brdrcf2\clbrdrr\brdrs\brdrw15\brdrcf2\cellx")
                            .Append(right);
                    }
                    for (var column = 0; column < rows[row].Length; column++)
                    {
                        rtf.Append(@"\pard\sb0\sa0\intbl ");
                        Content(block, new Cell(row, column), rows[row][column]);
                        rtf.Append(@"\cell ");
                    }
                    rtf.Append(@"\row ");
                }
                continue;
            }

            rtf.Append(@"\pard\sb0\sa0\f0\fs24 ");
            if (block.Content is { } richText)
            {
                if (block.Kind == "checklist")
                {
                    rtf.Append(@"\li").Append(block.Depth * 480).Append(' ');
                    rtf.Append(block.Checked ? @"\u9745? " : @"\u9744? ");
                }
                rtf.Append(block.Style switch
                {
                    "title" => @"\fs40\b ",
                    "heading" => @"\fs32\b ",
                    "subheading" => @"\fs28\b ",
                    "bullet" => @"\u8226? ",
                    "dashed" => "- ",
                    "numbered" => number + ". ",
                    "quote" => @"\li480 ",
                    "monospaced" => @"\f1 ",
                    _ => "",
                });
                Content(block, null, richText);
                rtf.Append(@"\b0\fs24 ");
            }
            else
            {
                Boundary();
                if (block.Kind == "note_link")
                {
                    rtf.Append(@"{\field{\*\fldinst HYPERLINK ""notes://note/");
                    AppendRtfText(rtf, new RichText(block.NoteId ?? "", []));
                    rtf.Append(@"""}{\fldrslt ");
                    AppendRtfText(rtf, new RichText(LibraryLinkLabel(block), []));
                    rtf.Append("}}");
                }
                else if (block.Kind == "image")
                {
                    var image = offline!.Call<ImageDataDto>(new WireObject { ["type"] = "image_data", ["id"] = block.AttachmentId });
                    var bytes = Convert.FromBase64String(image.Data);
                    rtf.Append(@"{\pict\pngblip\picwgoal2400 ").Append(Convert.ToHexString(bytes)).Append('}');
                }
                else
                    throw new InvalidOperationException($"Unsupported native block kind {block.Kind}.");
                Boundary();
                segments.Add(new LibrarySegment(block.Id, null, null));
            }
            rtf.Append(@"\par ");
        }
        return (Encoding.ASCII.GetBytes(rtf.Append('}').ToString()), [.. segments]);
    }

    private string LibraryLinkLabel(Block block)
    {
        if (block.Label is { } label) return label;
        try { return GetNote(block.NoteId!).DisplayTitle; }
        catch (InvalidOperationException) { return "Ghi chú không còn tồn tại"; }
    }

    private IEnumerable<string> LibraryDocumentOrder()
    {
        if (ChecklistSort.IsChecked != true) return blockOrder;
        var display = new List<string>(blockOrder);
        for (var start = 0; start < display.Count;)
        {
            if (blockData[display[start]].Kind != "checklist")
            {
                start++;
                continue;
            }
            var end = start + 1;
            while (end < display.Count && blockData[display[end]].Kind == "checklist") end++;
            var sorted = display.GetRange(start, end - start).OrderBy(id => blockData[id].Checked).ToArray();
            for (var index = 0; index < sorted.Length; index++) display[start + index] = sorted[index];
            start = end;
        }
        return display;
    }

    private static void AppendRtfText(StringBuilder rtf, RichText value, int titleEnd = 0)
    {
        var boundaries = value.Marks.SelectMany(mark => new[] { mark.Start, mark.End })
            .Append(0).Append(titleEnd).Append(value.Text.Length).Distinct().Order().ToArray();
        for (var index = 0; index < boundaries.Length - 1; index++)
        {
            var from = boundaries[index];
            var to = boundaries[index + 1];
            rtf.Append('{');
            if (from < titleEnd) rtf.Append(@"\fs40\b ");
            foreach (var mark in value.Marks.Where(mark => mark.Start <= from && mark.End >= to))
                rtf.Append(mark.Style switch
                {
                    "bold" => @"\b ",
                    "italic" => @"\i ",
                    "underline" => @"\ul ",
                    "strikethrough" => @"\strike ",
                    _ => "",
                });
            foreach (var ch in value.Text.AsSpan(from, to - from))
            {
                if (ch is '\\' or '{' or '}') rtf.Append('\\').Append(ch);
                else if (ch is '\r' or '\n') rtf.Append(@"\line ");
                else if (ch == '\t') rtf.Append(@"\tab ");
                else if (ch >= 32 && ch < 127) rtf.Append(ch);
                else rtf.Append(@"\u").Append((short)ch).Append('?');
            }
            rtf.Append('}');
        }
    }

    private int? ToNativePosition(LibraryPoint position)
    {
        var index = Array.FindIndex(librarySegments, segment => segment.Id == position.Id && segment.Cell == position.Cell);
        if (index < 0) return null;
        var span = librarySpans[index];
        var offset = Math.Clamp(position.Offset, 0, span.End - span.Start);
        if (librarySegments[index].Text is { } text) offset = ClampCaret(text, offset);
        return span.Start + offset;
    }

    private LibrarySelection? ToLibrarySelection(int anchor, int activePosition)
    {
        LibraryPoint? Find(int position)
        {
            for (var index = 0; index < librarySpans.Length; index++)
            {
                var span = librarySpans[index];
                if (position < span.Start || position > span.End) continue;
                var segment = librarySegments[index];
                var offset = position - span.Start;
                if (segment.Text is { } text) offset = ClampCaret(text, offset);
                return new LibraryPoint(segment.Id, segment.Cell, offset);
            }
            return null;
        }
        return Find(anchor) is { } first && Find(activePosition) is { } last ? new LibrarySelection(first, last) : null;
    }

    private void TraceLibraryIme(string message)
    {
        if (!libraryImeDiagnostics || dataRoot is null) return;
        try { File.AppendAllText(Path.Combine(dataRoot, "native-library-telex.txt"), message + Environment.NewLine); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void TraceLibrarySelection(string message)
    {
        if (!libraryImeDiagnostics || libraryCanvas == 0) return;
        var exact = GetLibraryCanvasSelection(libraryCanvas, out var span);
        var selection = ToLibrarySelection(span.Start, span.End);
        TraceLibraryIme($"{message} | revision={revision} | TOM {span.Start}->{span.End} exact={exact} | {selection}");
    }

    private bool ApplyLibraryCanvasEdit(CanvasCommand command, int anchor, int activePosition, nint nativeText)
    {
        if (command is >= CanvasCommand.TableResizeHitTest and <= CanvasCommand.TableResizeCancel)
            return HandleTableResize(command, anchor, activePosition);
        if (command is CanvasCommand.TablePointerMoved or CanvasCommand.TablePointerLeft or CanvasCommand.TablePointerReset)
        {
            if (command == CanvasCommand.TablePointerMoved) UpdateTableHover(anchor, activePosition);
            else if (command == CanvasCommand.TablePointerLeft) ScheduleTableHoverExit();
            else HideTableHover();
            return true;
        }
        var text = Marshal.PtrToStringUni(nativeText) ?? "";
        return DispatchLibraryEdit(command, anchor, activePosition, text);
    }

    private bool DispatchLibraryEdit(CanvasCommand command, int anchor, int activePosition, string text)
    {
        if (command == CanvasCommand.ImeTrace)
        {
            TraceLibraryIme(text);
            return true;
        }
        var from = Math.Min(anchor, activePosition);
        var to = Math.Max(anchor, activePosition);
        if (command == CanvasCommand.SelectionChanged)
        {
            ResetAutoLock();
            UpdateEditorCommands();
            return true;
        }
        FlushTyping();
        if (pending is not null) return true;
        if (command == CanvasCommand.Shortcut) return HandleLibraryShortcut(text);
        if (command == CanvasCommand.ToggleChecklist)
        {
            var index = Array.FindIndex(librarySpans, span => span.Start - 2 <= from && from < span.Start);
            if (index < 0) return false;
            var segment = librarySegments[index];
            if (segment.Cell is not null || blockData[segment.Id].Kind != "checklist" || ReadOnlyNote) return false;
            Run(() => ToggleLibraryChecklist(segment.Id));
            return true;
        }
        if (command is CanvasCommand.Tab or CanvasCommand.BackTab)
            return MoveLibraryTab(command == CanvasCommand.BackTab);
        if (command == CanvasCommand.OpenLink || command == CanvasCommand.Enter && from == to)
        {
            var point = ToLibrarySelection(from, from)?.Active;
            if (point is not null && blockData.TryGetValue(point.Id, out var block) &&
                block.Kind == "note_link" && block.NoteId is { } destination)
            {
                DispatcherQueue.TryEnqueue(() => Run(() => OpenLinkedNote(destination)));
                return true;
            }
            if (command == CanvasCommand.OpenLink) return false;
        }
        if (command is CanvasCommand.Copy or CanvasCommand.Cut)
        {
            if (libraryCanvas == 0 || dialogOpen || libraryComposing || from == to) return false;
            Run(() =>
            {
                ResetAutoLock();
                var (plain, html) = BuildLibraryClipboard(from, to);
                var clipboard = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
                clipboard.SetText(plain);
                clipboard.SetHtmlFormat(HtmlFormatHelper.CreateHtmlFormat(html));
                Clipboard.SetContent(clipboard);
                Clipboard.Flush();
                TraceLibrarySelection("Copied logical selection");
                if (command == CanvasCommand.Cut && !ReadOnlyNote)
                    DispatchLibraryEdit(CanvasCommand.DeleteForward, anchor, activePosition, "");
            });
            return true;
        }
        if (command == CanvasCommand.Paste)
        {
            if (libraryCanvas == 0 || dialogOpen || libraryComposing || ReadOnlyNote) return false;
            ResetAutoLock();
            _ = PasteLibraryContent(new NativeSpan(anchor, activePosition));
            return true;
        }

        var originalSelection = ToLibrarySelection(anchor, activePosition);
        if (command == CanvasCommand.ImeStart)
        {
            var first = anchor <= activePosition ? originalSelection?.Anchor : originalSelection?.Active;
            if (ReadOnlyNote || dialogOpen || first is null || blockData[first.Id].Content is null && first.Cell is null)
                return false;
            libraryComposing = true;
            ResetAutoLock();
            TraceLibrarySelection("Composition armed");
            Report();
            return true;
        }
        var settling = command is CanvasCommand.ImeCommit or CanvasCommand.ImeCancel;
        if (settling)
        {
            libraryComposing = false;
            librarySelection = originalSelection;
            if (!TryProjectLibraryCanvas())
                return false;
            if (command == CanvasCommand.ImeCancel)
                TraceLibrarySelection("Telex cancelled");
            Report();
        }
        Run(() =>
        {
            ResetAutoLock();
            if (command == CanvasCommand.ImeCancel) return;
            if (ReadOnlyNote || dialogOpen || libraryCanvas == 0) return;
            if (command is CanvasCommand.Undo or CanvasCommand.Redo)
            {
                History(command == CanvasCommand.Redo);
                return;
            }
            if (command is CanvasCommand.DeleteBackward or CanvasCommand.DeleteForward &&
                DeleteParagraphBreaks(from, to, command, originalSelection)) return;
            var operations = new List<object>();
            var enter = command == CanvasCommand.Enter;
            if (command == CanvasCommand.SoftEnter || enter && ToLibrarySelection(from, from)?.Active.Cell is not null)
            {
                enter = false;
                text = "\n";
            }
            LibrarySelection? after = null;
            var first = anchor <= activePosition ? originalSelection?.Anchor : originalSelection?.Active;
            var last = anchor <= activePosition ? originalSelection?.Active : originalSelection?.Anchor;
            var paragraphs = first?.Cell is null ? text.Split('\r') : [text.Replace('\r', '\n')];
            text = paragraphs[0];
            var needsInsertion = text.Length != 0 || paragraphs.Length > 1;
            var selectedTables = new HashSet<string>();
            if (from < to)
            {
                foreach (var table in librarySegments.Select((segment, index) => (segment, span: librarySpans[index]))
                    .Where(item => item.segment.Cell is not null).GroupBy(item => item.segment.Id))
                {
                    if (from < table.First().span.Start && to > table.Last().span.End)
                        selectedTables.Add(table.Key);
                }
            }
            foreach (var id in selectedTables) operations.Add(new WireObject { ["type"] = "remove_embed", ["id"] = id });

            for (var index = 0; index < librarySegments.Length; index++)
            {
                var span = librarySpans[index];
                var segment = librarySegments[index];
                if (selectedTables.Contains(segment.Id)) continue;
                if (segment.Embed)
                {
                    if ((from < to && from < span.End && to > span.Start) ||
                        (from == to && command == CanvasCommand.DeleteForward && from == span.Start))
                        operations.Add(new WireObject { ["type"] = "remove_embed", ["id"] = segment.Id });
                    continue;
                }
                var length = segment.Text!.Length;
                var start = Math.Clamp(from - span.Start, 0, length);
                var end = Math.Clamp(to - span.Start, 0, length);
                if (from == to && from >= span.Start && from <= span.End)
                {
                    if (command == CanvasCommand.DeleteForward && end < length)
                        end += char.IsHighSurrogate(segment.Text[end]) && end + 1 < length ? 2 : 1;
                    if (command == CanvasCommand.DeleteBackward && start > 0)
                        start -= char.IsLowSurrogate(segment.Text[start - 1]) && start > 1 ? 2 : 1;
                }
                var insert = needsInsertion && (first is { } startPoint && segment.Id == startPoint.Id
                    && segment.Cell == startPoint.Cell || end > start ||
                    from == to && from >= span.Start && from <= span.End);
                if (!insert && start == end)
                    continue;
                var replacement = insert ? text : "";
                var checklistTrigger = insert && paragraphs.Length == 1 && segment.Cell is null &&
                    blockData[segment.Id].Kind != "checklist" &&
                    length - (end - start) + replacement.Length == 3 &&
                    string.Concat(segment.Text.AsSpan(0, start), replacement, segment.Text.AsSpan(end)) == "[] ";
                var editStart = checklistTrigger ? 0 : start;
                var editEnd = checklistTrigger ? length : end;
                if (checklistTrigger) replacement = "";
                if (insert || after is null)
                {
                    var caret = new LibraryPoint(segment.Id, segment.Cell, editStart + replacement.Length);
                    after = new LibrarySelection(caret, caret);
                }
                operations.Add(new WireObject { ["type"] = "replace", ["id"] = segment.Id, ["cell"] = segment.Cell,
                    ["start"] = editStart, ["end"] = editEnd, ["text"] = replacement });
                if (checklistTrigger)
                    operations.Add(new WireObject { ["type"] = "paragraph_style", ["id"] = segment.Id, ["style"] = (string?)null, ["checklist"] = true });
                needsInsertion &= !insert;
            }
            if (first is { Cell: null } && last is { Cell: null } && first.Id != last.Id &&
                blockData[first.Id].Content is not null && blockData[last.Id].Content is not null &&
                (ChecklistSort.IsChecked != true || blockData[first.Id].Kind != "checklist" && blockData[last.Id].Kind != "checklist"))
            {
                var startBlock = blockOrder.IndexOf(first.Id);
                var endBlock = blockOrder.IndexOf(last.Id);
                for (var index = endBlock; index > startBlock; index--)
                {
                    var id = blockOrder[index];
                    if (blockData[id].Content is not null)
                        operations.Add(new WireObject { ["type"] = "merge_previous", ["id"] = id });
                }
                var caret = new LibraryPoint(first.Id, null, first.Offset + text.Length);
                after = new LibrarySelection(caret, caret);
            }
            if (paragraphs.Length > 1 && after?.Active is { Cell: null } point)
            {
                var splitType = blockData[point.Id].Kind == "checklist" ? "split_checklist" : "split_paragraph";
                foreach (var paragraph in paragraphs.Skip(1))
                {
                    var id = Guid.NewGuid().ToString("N");
                    operations.Add(new WireObject { ["type"] = splitType, ["id"] = point.Id, ["offset"] = point.Offset, ["new_id"] = id });
                    if (paragraph.Length != 0)
                        operations.Add(new WireObject { ["type"] = "replace", ["id"] = id, ["start"] = 0, ["end"] = 0, ["text"] = paragraph });
                    point = new LibraryPoint(id, null, paragraph.Length);
                }
                after = new LibrarySelection(point, point);
            }
            if (enter)
            {
                var enterPoint = after?.Active ?? first;
                if (enterPoint is { Cell: null } && blockData.TryGetValue(enterPoint.Id, out var block) && block.Content is { } content)
                {
                    if (block.Kind == "checklist" && content.Text.Length == 0 && from == to)
                        operations.Add(new WireObject { ["type"] = "paragraph_style", ["id"] = enterPoint.Id, ["style"] = (string?)null, ["checklist"] = false });
                    else
                    {
                        var id = Guid.NewGuid().ToString("N");
                        operations.Add(new WireObject { ["type"] = block.Kind == "checklist" ? "split_checklist" : "split_paragraph",
                            ["id"] = enterPoint.Id, ["offset"] = enterPoint.Offset, ["new_id"] = id });
                        var caret = new LibraryPoint(id, null, 0);
                        after = new LibrarySelection(caret, caret);
                    }
                }
            }
            if (operations.Count != 0 && !needsInsertion)
            {
                if (command != CanvasCommand.Insert || text.EndsWith('>') ||
                    !TryBeginTyping([.. operations], originalSelection, after))
                    CommitLibraryOperations([.. operations], originalSelection, after ?? originalSelection);
                if (libraryEditor != 0) SendLibraryMessage(libraryEditor, 0x00B7, 0, 0); // EM_SCROLLCARET
                if (text.EndsWith('>') && after?.Active is { Cell: null } caret)
                    SuggestLibraryLink(caret);
                if (command == CanvasCommand.ImeCommit)
                    TraceLibrarySelection($"Telex commit [{text}]");
            }
        });
        if (settling && pendingSyncReload && pending is null)
            DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                () => Run(ReloadCurrentNotePreservingSelection));
        return true;
    }

    private bool DeleteParagraphBreaks(int from, int to, CanvasCommand command, LibrarySelection? before)
    {
        // Work in display order. Merging into a bullet would discard the next checkbox's state.
        bool Empty(int index) => index >= 0 && index < librarySegments.Length &&
            librarySegments[index] is { Cell: null, Text: "", Id: var id } &&
            blockData[id].Style != "title";

        var start = Array.FindIndex(librarySpans, span => span.End >= from);
        if (start < 0) return false;
        var end = start;
        var backwards = command == CanvasCommand.DeleteBackward;
        if (from == to)
        {
            if (!Empty(start))
            {
                if (librarySegments[start].Cell is not null || librarySegments[start].Embed ||
                    from != (backwards ? librarySpans[start].Start : librarySpans[start].End)) return false;
                var adjacent = start + (backwards ? -1 : 1);
                if (!Empty(adjacent))
                {
                    if (adjacent < 0 || adjacent >= librarySegments.Length ||
                        librarySegments[adjacent].Cell is not null || librarySegments[adjacent].Embed)
                        return false;
                    var left = librarySegments[Math.Min(start, adjacent)];
                    var right = librarySegments[Math.Max(start, adjacent)];
                    // A sorted checkbox may have a different predecessor in storage.
                    if (blockData[left.Id].Kind == "checklist" || blockData[right.Id].Kind == "checklist")
                        return false;
                    var join = new LibraryPoint(left.Id, null, left.Text!.Length);
                    CommitLibraryOperations([new WireObject { ["type"] = "merge_previous", ["id"] = right.Id }],
                        before, new LibrarySelection(join, join));
                    return true;
                }
                start = adjacent;
                end = start;
                backwards = !backwards;
            }
        }
        else
        {
            var startsOnEmpty = Empty(start);
            if (from == librarySpans[start].End && !startsOnEmpty) start++;
            end = Array.FindLastIndex(librarySpans, span => span.Start <= to);
            // A selection from one blank line to the next covers only the first break.
            if (end >= 0 && to == librarySpans[end].Start && (startsOnEmpty || !Empty(end))) end--;
            if (start > end) return false;
            for (var i = start; i <= end; i++)
                if (!Empty(i)) return false;
            backwards = false;
        }

        var next = end + 1;
        var previous = start - 1;
        if (previous < 0 && next == librarySegments.Length) return false;
        var target = previous >= 0 && (backwards || next == librarySegments.Length) ? previous : next;
        var segment = librarySegments[target];
        var caret = new LibraryPoint(segment.Id, segment.Cell, target == previous ? segment.Text?.Length ?? 0 : 0);
        var operations = librarySegments[start..next]
            .Select(item => new WireObject { ["type"] = "remove_empty_paragraph", ["id"] = item.Id }).ToArray();
        CommitLibraryOperations(operations, before, new LibrarySelection(caret, caret));
        return true;
    }

    private void SuggestLibraryLink(LibraryPoint caret)
    {
        if (dialogOpen || ReadOnlyNote || caret.Offset < 2 ||
            !blockData.TryGetValue(caret.Id, out var block) || block.Content is not { } content ||
            caret.Offset > content.Text.Length || content.Text.AsSpan(caret.Offset - 2, 2) is not ['>', '>']) return;
        var note = currentNote?.Id;
        var expected = revision;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (note == currentNote?.Id && revision == expected && !IsComposing &&
                CurrentLibrarySelection() is { } selection && selection.Anchor == caret && selection.Active == caret)
                _ = ShowLinkPicker(caret.Id, caret.Offset - 2, caret.Offset);
        });
    }

    private Action? finishTyping;
#if DEBUG
    private bool measureSynchronousTyping;
#endif
    private Block? typingPreview;

    private bool AlreadyDisplayed(Block previous, Block current) =>
        ReferenceEquals(previous, typingPreview) && current.Content is { Marks.Length: 0 } content &&
        (current with { Content = previous.Content }) == previous && previous.Content?.Text == content.Text;

    private void FlushTyping()
    {
        var finish = finishTyping;
        finishTyping = null;
        if (finish is not null) Run(finish);
    }

    // One outstanding write. Paint a plain edit now and reconcile on the UI thread.
    // Structural edits, marked text and IME commits use the authoritative projection.
    private bool TryBeginTyping(object[] operations, LibrarySelection? before, LibrarySelection? after)
    {
        if (offline is not { } session || currentNote?.Locked != false || IsComposing ||
            operations is not [WireObject op] || op["type"] is not "replace" ||
            op["cell"] is not null || op["id"] is not string id || op["text"] is not string text ||
            op["start"] is not int start || op["end"] is not int end ||
            !blockData.TryGetValue(id, out var block) || block.Content is not { Marks.Length: 0 } content)
            return false;
#if DEBUG
        if (measureSynchronousTyping ||
            dataRoot is not null && File.Exists(Path.Combine(dataRoot, "m2-hold-failures"))) return false;
#endif
        var preview = block with { Content = content with { Text = content.Text.Remove(start, end - start).Insert(start, text) } };
        librarySelection = after;
        if (!TryPatchLibraryText(block, preview)) return false;
        blockData[id] = typingPreview = preview;
        var expected = revision;
        var write = session.BeginTyping(expected, operations);
        Action finish = () =>
        {
            var first = true;
            Commit(() =>
            {
                var initial = first;
                first = false;
                var update = initial ? write.GetAwaiter().GetResult() : session.Apply(expected, operations, false);
                libraryUndo.Push(new LibraryHistory(before, after));
                libraryRedo.Clear();
                return update;
            });
            typingPreview = null;
        };
        finishTyping = finish;
        Status.Text = "Đang lưu…";
        _ = CompleteTypingAsync(write, finish);
        return true;
    }

    private async Task CompleteTypingAsync(Task<EditorUpdate> write, Action finish)
    {
        // FlushTyping observes failures through Commit so retry keeps the original edit.
        await Task.WhenAny(write);
        if (ReferenceEquals(finishTyping, finish)) FlushTyping();
    }

    private void CommitLibraryOperations(object[] operations, LibrarySelection? before, LibrarySelection? after)
    {
        FlushTyping();
#if DEBUG
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        var session = offline!;
        var expected = revision;
        Commit(() =>
        {
            var update = session.Apply(expected, operations, external: false);
            if (update.Patches.Length > 0)
            {
                libraryUndo.Push(new LibraryHistory(before, after));
                libraryRedo.Clear();
            }
            librarySelection = after;
            return update;
        });
#if DEBUG
        acceptanceProjections?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
#endif
    }

    private bool TryLibraryHistory(bool redo)
    {
        if (libraryCanvas == 0 || offline is not { } session) return false;
        var from = redo ? libraryRedo : libraryUndo;
        var to = redo ? libraryUndo : libraryRedo;
        if (!from.TryPeek(out var entry)) return false;
        var expected = revision;
        Commit(() =>
        {
            var update = session.History(expected, redo);
            if (update.Patches.Length > 0)
            {
                to.Push(from.Pop());
                librarySelection = redo ? entry.After : entry.Before;
            }
            return update;
        }, redo);
        TraceLibrarySelection(redo ? "Rust redo" : "Rust undo");
        return true;
    }

    private void PlaceLibraryCanvas()
    {
        if (dialogOpen || libraryMenuOpen) HideTableHover();
        if (libraryEditor == 0 || EditorSurface.XamlRoot is not { Content: { } root } xamlRoot)
            return;
        var origin = EditorSurface.TransformToVisual(root).TransformPoint(new Point(0, 0));
        var scale = xamlRoot.RasterizationScale;
        const uint noActivate = 0x0010;
        const uint show = 0x0040;
        const uint hide = 0x0080;
        NativeRichEditHost.SetWindowPos(libraryEditor, 0,
            (int)Math.Round(origin.X * scale), (int)Math.Round(origin.Y * scale),
            (int)Math.Round(EditorSurface.ActualWidth * scale), (int)Math.Round(EditorSurface.ActualHeight * scale),
            noActivate | (dialogOpen || libraryMenuOpen ? hide : show));
        NativeRichEditHost.BalanceMargins(libraryEditor, GetDpiForWindow(libraryEditor));
    }

    private void SetLibraryEditLock()
    {
        if (ReadOnlyNote) HideTableHover();
        const uint setReadOnly = 0x0400 + 31;
        if (libraryEditor != 0)
            SendLibraryMessage(libraryEditor, setReadOnly, ReadOnlyNote ? 1u : 0u, 0);
    }

    private void UpdateLibraryTheme()
    {
        const uint setBackgroundColor = 0x0400 + 67;
        SendLibraryMessage(libraryEditor, setBackgroundColor, 0,
            EditorSurface.ActualTheme == ElementTheme.Dark ? 0x001E1E1E : 0x00FFFFFF);
    }

    private void ReleaseLibraryCanvas()
    {
        CancelTableResize();
        tableMenuTarget = null;
        if (tableHoverMenuOpen) TableHoverMenu.Hide();
        tableHoverMenuOpen = false;
        HideTableHover();
        if (libraryCanvas != 0) CloseLibraryCanvas(libraryCanvas);
        if (libraryEditor != 0) NativeRichEditHost.DestroyWindow(libraryEditor);
        if (libraryModule != 0) NativeLibrary.Free(libraryModule);
        libraryCanvas = libraryEditor = libraryModule = 0;
        libraryEditCallback = null;
        librarySegments = [];
        librarySpans = [];
        librarySelection = null;
        libraryComposing = false;
        libraryMenuOpen = false;
        libraryLoadError = null;
        libraryUndo.Clear();
        libraryRedo.Clear();
    }

#if DEBUG
    private async Task VerifyLibraryCanvas(string root)
    {
        var result = new List<string>();
        static void RequireCanvas(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
        }
        try
        {
            if (Environment.GetCommandLineArgs().Contains("--verify-typing-only"))
            {
                foreach (var synchronous in new[] { true, false })
                {
                    measureSynchronousTyping = synchronous;
                    result.Add(synchronous ? "Synchronous" : "Background");
                    foreach (var bytes in new[] { 1024, 130_000 })
                        result.Add(await MeasureNativeEditProjection(bytes));
                }
                return;
            }
            CreateNote();
            RequireCanvas(libraryCanvas != 0, "Empty note did not mount the native canvas.");
            var first = blockOrder[0];
            var firstText = "Trước bảng";
            const string firstCell = "A1 Tiếng Việt 😀xy";
            ApplyBatch([
                new WireObject { ["type"] = "replace", ["id"] = first, ["start"] = 0, ["end"] = 0, ["text"] = firstText },
                new WireObject
                {
                    ["type"] = "insert_at", ["id"] = first, ["start"] = firstText.Length, ["end"] = firstText.Length,
                    ["tail_id"] = "body-after",
                    ["block"] = new WireObject { ["id"] = "body-table", ["kind"] = "table", ["rows"] = new[]
                    {
                        new[] { new RichText(firstCell, [new Mark(0, 2, "bold")]), new RichText("A2", []) },
                        new[] { new RichText("B1", []), new RichText("B2", []) },
                    } },
                },
                new WireObject { ["type"] = "replace", ["id"] = "body-after", ["start"] = 0, ["end"] = 0, ["text"] = "Sau bảng" },
            ]);
            var tail = blockOrder[^1];
            Apply(new WireObject
            {
                ["type"] = "insert_at", ["id"] = tail, ["start"] = "Sau bảng".Length, ["end"] = "Sau bảng".Length,
                ["tail_id"] = "link-tail",
                ["block"] = new WireObject { ["id"] = "body-link", ["kind"] = "note_link", ["note_id"] = currentNote!.Id, ["label"] = "Thẻ liên kết" },
            });
            var png = Convert.ToBase64String(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "M1", "pixel.png")));
            var beforeImage = revision;
            Commit(() => offline!.Call<EditorUpdate>(new WireObject
                { ["type"] = "paste_image", ["revision"] = beforeImage, ["id"] = "link-tail", ["start"] = 0, ["end"] = 0, ["png"] = png }));
            RequireCanvas(libraryCanvas != 0 && librarySegments.Count(span => span.Cell is not null) == 4 &&
                librarySegments.Count(span => span.Embed) == 2, "Mixed snapshot did not mount in the main editor.");
            result.Add("Mixed note projected from the main editor snapshot");

            var cellIndex = Array.FindIndex(librarySegments, span => span.Id == "body-table" && span.Cell == new Cell(0, 0));
            var beforeTable = librarySpans[0].Start + "Trước ".Length;
            var inTable = librarySpans[cellIndex].Start + 2;
            var afterTable = ToNativePosition(new LibraryPoint("body-after", null, "Sau ".Length))!.Value;
            foreach (var (start, end) in new[] { (beforeTable, inTable), (inTable, beforeTable),
                (inTable, afterTable), (afterTable, inTable), (beforeTable, afterTable) })
            {
                var startFound = GetLibraryCanvasPoint(libraryCanvas, start, out var startPoint);
                var endFound = GetLibraryCanvasPoint(libraryCanvas, end, out var endPoint);
                RequireCanvas(startFound && endFound, "Could not locate a drag endpoint.");
                SendLibraryMessage(libraryEditor, 0x0201, 1, startPoint.MousePosition);
                SendLibraryMessage(libraryEditor, 0x0200, 1, endPoint.MousePosition);
                SendLibraryMessage(libraryEditor, 0x0202, 0, endPoint.MousePosition);
                RequireCanvas(GetLibraryCanvasSelection(libraryCanvas, out var selected) &&
                    selected == new NativeSpan(start, end), $"Drag {start}->{end} selected {selected}.");
            }
            result.Add("Mouse selection preserved both directed endpoints across paragraphs and table cells");

            SendLibraryMessage(libraryEditor, 0x0301, 0, 0);
            var clipboard = Clipboard.GetContent();
            RequireCanvas(await clipboard.GetTextAsync() == $"bảng\r\n{firstCell}\tA2\r\nB1\tB2\r\nSau ",
                "Clipboard Unicode text did not include both paragraphs and every selected cell.");
            var copiedHtml = await clipboard.GetHtmlFormatAsync();
            RequireCanvas(copiedHtml.Contains("<table>") && copiedHtml.Contains("<strong>A1</strong>") &&
                copiedHtml.Contains("<td>B2</td>"), "Clipboard HTML lost table cells or inline formatting.");
            result.Add("WM_COPY exported one selection with Unicode text and HTML table formatting");

            var crossRevision = revision;
            SendLibraryMessage(libraryEditor, 0x0102, 'X', 0);
            RequireCanvas(revision == crossRevision + 1 && !blockData.ContainsKey("body-table") &&
                !blockData.ContainsKey("body-after") && blockData[first].Content!.Text == "Trước Xbảng",
                "One edit should replace a fully enclosed table and join the remaining paragraph text.");
            History(false);
            RequireCanvas(revision == crossRevision + 2 && blockData["body-table"].Rows![0][0].Text == firstCell &&
                blockData["body-after"].Content!.Text == "Sau bảng" &&
                GetLibraryCanvasSelection(libraryCanvas, out var crossSelection) &&
                crossSelection == new NativeSpan(beforeTable, afterTable),
                "Undo should restore the table and both directed endpoints.");
            result.Add("Typing across a whole table replaced it in one Rust edit and undo restored the table");

            var partialRevision = revision;
            SelectLibraryCanvas(libraryCanvas, inTable, beforeTable);
            SendLibraryMessage(libraryEditor, 0x0102, 'Q', 0);
            RequireCanvas(revision == partialRevision + 1 && blockData[first].Content!.Text == "Trước Q" &&
                blockData["body-table"].Rows![0][0].Text == firstCell[2..] &&
                blockData["body-table"].Rows![0][1].Text == "A2",
                "Replacing a partial table selection must retain the table and unselected cells.");
            History(false);
            result.Add("Reversed selection into A1 retained the remaining table and undo restored its contents");

            foreach (var directed in new[] { new NativeSpan(beforeTable, inTable), new NativeSpan(inTable, beforeTable) })
            {
                SelectLibraryCanvas(libraryCanvas, directed.Start, directed.End);
                var beforeIme = revision;
                RequireCanvas(VerifyLibraryImeDraft(libraryCanvas, "tiếng") && revision == beforeIme + 1 &&
                    ReadNativeTestField(first) == "Trước tiếng" &&
                    ReadNativeTestField("body-table", new(0, 0)) == firstCell[2..] &&
                    ReadNativeTestField("body-table", new(0, 1)) == "A2" &&
                    ReadNativeTestField("body-table", new(1, 0)) == "B1" &&
                    ReadNativeTestField("body-table", new(1, 1)) == "B2" &&
                    ReadNativeTestField("body-after") == "Sau bảng",
                    "Partial IME replacement must preserve the unselected cell text and following paragraph.");
                History(false);
                RequireCanvas(revision == beforeIme + 2 && ReadNativeTestField(first) == firstText &&
                    ReadNativeTestField("body-table", new(0, 0)) == firstCell &&
                    GetLibraryCanvasSelection(libraryCanvas, out var imeUndo) && imeUndo == directed,
                    "Undo of partial IME replacement must restore the exact directed range.");
            }
            result.Add("Partial-cell IME replacement preserves unselected cells and restores both selection directions");

            var replacementData = new DataPackage();
            replacementData.SetText("tiếng");
            Clipboard.SetContent(replacementData);
            SelectLibraryCanvas(libraryCanvas, beforeTable, afterTable);
            var beforePaste = revision;
            SendLibraryMessage(libraryEditor, 0x0302, 0, 0);
            for (var attempt = 0; revision == beforePaste && attempt < 80; attempt++) await Task.Delay(25);
            RequireCanvas(revision == beforePaste + 1 && blockData[first].Content!.Text == "Trước tiếngbảng" &&
                !blockData.ContainsKey("body-table"), "Unicode paste did not replace the whole selection.");
            History(false);
            RequireCanvas(blockData["body-table"].Rows![0][0].Text == firstCell, "Undo did not restore the pasted-over table.");
            result.Add("Unicode plain-text paste replaced the whole selection, and undo restored the table");

            var caret = librarySpans[cellIndex].End - 2;
            var endOfCell = librarySpans[cellIndex].End;
            var beforeEdit = revision;
            SelectLibraryCanvas(libraryCanvas, endOfCell, caret);
            SendLibraryMessage(libraryEditor, 0x0102, '!', 0);
            RequireCanvas(libraryCanvas != 0 && revision == beforeEdit + 1 &&
                blockData["body-table"].Rows![0][0].Text == "A1 Tiếng Việt 😀!",
                "Native typing did not commit the exact table cell.");
            History(false);
            RequireCanvas(libraryCanvas != 0 && revision == beforeEdit + 2 &&
                blockData["body-table"].Rows![0][0].Text == firstCell &&
                GetLibraryCanvasSelection(libraryCanvas, out var restored) && restored == new NativeSpan(endOfCell, caret),
                "Main editor undo did not restore the exact table cell and directed selection.");
            result.Add("Native WM_CHAR in A1 and main Rust undo restored the directed selection");

            var embedIndices = Enumerable.Range(0, librarySegments.Length).Where(index => librarySegments[index].Embed).ToArray();
            SelectLibraryCanvas(libraryCanvas, librarySpans[embedIndices[0]].Start, librarySpans[embedIndices[^1]].End);
            beforeEdit = revision;
            SendLibraryMessage(libraryEditor, 0x0100, 0x2E, 0);
            RequireCanvas(libraryCanvas != 0 && revision == beforeEdit + 1 &&
                librarySegments.All(span => !span.Embed), "Native Delete did not remove both embeds in one revision.");
            History(false);
            RequireCanvas(libraryCanvas != 0 && revision == beforeEdit + 2 &&
                librarySegments.Count(span => span.Embed) == 2, "Main undo did not restore the two embeds.");
            result.Add("Native Delete of selected image and link in one revision, then Rust undo");

            var id = currentNote!.Id;
            SetCurrent(null);
            var note = offline!.Call<NoteItem[]>(new WireObject { ["type"] = "find", ["query"] = firstText }).Single(item => item.Id == id);
            SetCurrent(note);
            RequireCanvas(libraryCanvas != 0 && librarySegments.Count(span => span.Embed) == 2 &&
                blockData["body-table"].Rows![0][0].Text == firstCell, "Reopening the main note lost data.");
            result.Add("Main editor reopened the exact note after undo");

            SelectLibraryCanvas(libraryCanvas, beforeTable, inTable);
            Format("italic");
            RequireCanvas(blockData[first].Content!.Marks.Any(mark => mark.Style == "italic") &&
                blockData["body-table"].Rows![0][0].Marks.Any(mark => mark.Style == "italic") &&
                blockData["body-table"].Rows![0][1].Marks.All(mark => mark.Style != "italic"),
                "Toolbar format did not follow the logical selection across A1.");
            History(false);
            FindQuery.Text = "tieng viet";
            FindNext();
            RequireCanvas(CurrentLibrarySelection() is { Active.Cell: { Row: 0, Column: 0 } } found &&
                found.Active.Id == "body-table" && found.Active.Offset > found.Anchor.Offset,
                "Find did not select the original text in the correct cell.");
            ApplyTableOperation("table_insert_row");
            ApplyTableOperation("table_insert_column");
            RequireCanvas(blockData["body-table"].Rows!.Length == 3 &&
                blockData["body-table"].Rows![0].Length == 3 &&
                CurrentLibrarySelection()?.Active.Cell == new Cell(1, 1), "Toolbar table operations lost the new cell caret.");
            History(false);
            History(false);
            result.Add("Toolbar formatting, Unicode find, row and column operations, and Rust undo");

            RestoreLibraryCaret("body-after");
            var hoverSelection = CurrentLibrarySelection();
            var bottomRight = ToNativePosition(new LibraryPoint("body-table", new Cell(1, 1), 0))!.Value;
            var hoverPoint = At(bottomRight);
            SendLibraryMessage(libraryEditor, 0x0200, 0, hoverPoint.MousePosition);
            RequireCanvas(TableHoverPopup.IsOpen && tableHoverTarget?.Point == new EditorCommandPoint("body-table", new Cell(1, 1)) &&
                CurrentLibrarySelection() == hoverSelection, "Hover should target B2 while keeping the paragraph selection.");
            RequireCanvas(HitTestLibraryTable(hoverPoint.X + 1000, hoverPoint.Y, EditorSurface.XamlRoot.RasterizationScale) is null,
                "The blank area beside the table must not open the menu.");
            TableHoverMenu.ShowAt(TableHoverButton);
            var removeRow = TableHoverMenu.Items.OfType<Microsoft.UI.Xaml.Controls.MenuFlyoutItem>()
                .Single(item => Equals(item.Tag, "table_remove_row"));
            RequireCanvas(tableHoverMenuOpen && removeRow.IsEnabled, "The table flyout should enable removal from a two-row table.");
            TableHoverMenu.Hide();
            await WaitForTableMenuClose();
            RequireCanvas(CurrentLibrarySelection() == hoverSelection && GetEditorFocus() == libraryEditor,
                "Dismissing the table menu should restore focus without moving the selection.");
            SendLibraryMessage(libraryEditor, 0x0200, 0, hoverPoint.MousePosition);
            TableHoverMenu.ShowAt(TableHoverButton);
            var removeRowPeer = new Microsoft.UI.Xaml.Automation.Peers.MenuFlyoutItemAutomationPeer(removeRow);
            ((Microsoft.UI.Xaml.Automation.Provider.IInvokeProvider)removeRowPeer).Invoke();
            await WaitForTableMenuClose();
            RequireCanvas(blockData["body-table"].Rows is [{ Length: 2 }] &&
                blockData["body-table"].Rows![0][0].Text == firstCell &&
                CurrentLibrarySelection()?.Active.Cell == new Cell(0, 1), "Removing B2's row should focus A2 and keep A1.");
            var topRight = At(ToNativePosition(new LibraryPoint("body-table", new Cell(0, 1), 0))!.Value);
            SendLibraryMessage(libraryEditor, 0x0200, 0, topRight.MousePosition);
            TableHoverMenu.ShowAt(TableHoverButton);
            var removeColumn = TableHoverMenu.Items.OfType<Microsoft.UI.Xaml.Controls.MenuFlyoutItem>()
                .Single(item => Equals(item.Tag, "table_remove_column"));
            RequireCanvas(!removeRow.IsEnabled && removeColumn.IsEnabled, "The final row must be protected.");
            var removeColumnPeer = new Microsoft.UI.Xaml.Automation.Peers.MenuFlyoutItemAutomationPeer(removeColumn);
            ((Microsoft.UI.Xaml.Automation.Provider.IInvokeProvider)removeColumnPeer).Invoke();
            await WaitForTableMenuClose();
            RequireCanvas(blockData["body-table"].Rows is [[{ Text: firstCell }]] &&
                CurrentLibrarySelection()?.Active.Cell == new Cell(0, 0), "Removing the last column with neighbors should focus A1.");
            var onlyCell = At(ToNativePosition(new LibraryPoint("body-table", new Cell(0, 0), 0))!.Value);
            SendLibraryMessage(libraryEditor, 0x0200, 0, onlyCell.MousePosition);
            TableHoverMenu.ShowAt(TableHoverButton);
            RequireCanvas(!removeRow.IsEnabled && !removeColumn.IsEnabled, "A one-cell table must protect its row and column.");
            TableHoverMenu.Hide();
            await WaitForTableMenuClose();
            History(false);
            History(false);
            RequireCanvas(blockData["body-table"].Rows![1][1].Text == "B2" && CurrentLibrarySelection() == hoverSelection,
                "Undo should restore both the row and the selection before hover.");
            History(true);
            RequireCanvas(blockData["body-table"].Rows!.Length == 1, "Redo should remove the row again.");
            History(false);
            result.Add("Native table hover opens a flyout, preserves selection on dismiss, and removes the pointed row and column with undo and redo");

            async Task WaitForTableMenuClose()
            {
                for (var attempt = 0; tableHoverMenuOpen && attempt < 20; attempt++) await Task.Delay(25);
                RequireCanvas(!tableHoverMenuOpen, "The table flyout did not close.");
            }

            var resizeScale = EditorSurface.XamlRoot.RasterizationScale;
            var resizeHit = HitTestLibraryTable(hoverPoint.X, hoverPoint.Y, resizeScale)!;
            var outerEdge = hoverPoint with { X = (int)Math.Round(resizeHit.Right * resizeScale) };
            var innerEdge = outerEdge with { X = outerEdge.X - (int)Math.Round(TableCellWidthTwips / 15.0 * resizeScale) };
            var movedEdge = innerEdge with { X = innerEdge.X + (int)Math.Round(32 * resizeScale) };
            var resizeRevision = revision;
            SendLibraryMessage(libraryEditor, 0x0201, 1, innerEdge.MousePosition);
            var guideStart = TableResizeGuidePopup.HorizontalOffset;
            SendLibraryMessage(libraryEditor, 0x0200, 1, movedEdge.MousePosition);
            RequireCanvas(TableResizeGuidePopup.IsOpen && TableResizeGuidePopup.HorizontalOffset > guideStart &&
                revision == resizeRevision, "Dragging a divider should preview without committing.");
            SendLibraryMessage(libraryEditor, 0x0202, 0, movedEdge.MousePosition);
            var expectedWidth = TableCellWidthTwips + (int)Math.Round((movedEdge.X - innerEdge.X) * 15.0 / resizeScale);
            RequireCanvas(!TableResizeGuidePopup.IsOpen && revision == resizeRevision + 1 &&
                blockData["body-table"].ColumnWidthsTwips is [var resized, TableCellWidthTwips] && resized == expectedWidth &&
                CurrentLibrarySelection() == hoverSelection && blockData["body-table"].Rows![1][1].Text == "B2",
                "Dragging the inner divider should resize only A, keep the selection and preserve B2.");
            var resizedB2 = At(bottomRight);
            RequireCanvas(resizedB2.X - hoverPoint.X == movedEdge.X - innerEdge.X &&
                HitTestLibraryTable(resizedB2.X, resizedB2.Y, resizeScale)?.Point.Cell == new Cell(1, 1),
                "Rich Edit and menu hit testing should both use the saved width.");
            History(false);
            RequireCanvas(blockData["body-table"].ColumnWidthsTwips is null, "Undo should restore default widths.");
            SendLibraryMessage(libraryEditor, 0x0201, 1, outerEdge.MousePosition);
            RequireCanvas(tableResize?.Target.Point.Cell?.Column == 1, "The outer edge should resize the last column.");
            SendLibraryMessage(libraryEditor, 0x0100, 27, 0);
            RequireCanvas(!TableResizeGuidePopup.IsOpen && blockData["body-table"].ColumnWidthsTwips is null,
                "Escape should cancel the resize.");
            History(true);
            RequireCanvas(blockData["body-table"].ColumnWidthsTwips?[0] == expectedWidth, "Redo should restore the custom width.");

            SelectLibraryCanvas(libraryCanvas, afterTable, beforeTable);
            var bookmark = CurrentLibrarySelection();
            SetCurrent(null);
            SetCurrent(note);
            RequireCanvas(CurrentLibrarySelection() == bookmark, "Changing notes lost the directed native selection.");
            RequireCanvas(blockData["body-table"].ColumnWidthsTwips?[0] == expectedWidth,
                "Reopening the note should keep the resized column width.");
            result.Add("Native divider drag previews, applies one persistent resize, and supports cancel, undo and redo");
            offline.Apply(revision, [new WireObject { ["type"] = "replace", ["id"] = "link-tail", ["start"] = 0, ["end"] = 0, ["text"] = "Đồng bộ" }], external: true);
            ReloadCurrentNotePreservingSelection();
            RequireCanvas(CurrentLibrarySelection() == bookmark && blockData["link-tail"].Content!.Text == "Đồng bộ",
                "Reload after an external patch lost the directed native selection.");
            result.Add("Note switching and external reload restored directed block and cell bookmarks");

            CreateNote();
            var title = blockOrder[0];
            SendLibraryMessage(libraryEditor, 0x0102, 'T', 0);
            ApplyParagraphStyle("title");
            SendLibraryMessage(libraryEditor, 0x0102, '\r', 0);
            var body = blockOrder[^1];
            RequireCanvas(blockOrder.Count == 2 && blockData[title].Style == "title" && blockData[body].Kind == "paragraph" &&
                CurrentLibrarySelection()?.Active.Id == body, "Enter after Title did not start a Body paragraph.");
            RequireCanvas(GetLibraryParagraphMetrics(libraryCanvas, librarySpans[0].Start, out var titleAfter, out _) &&
                titleAfter is >= 0 and <= 3 &&
                GetLibraryParagraphMetrics(libraryCanvas, librarySpans[1].Start, out var bodyAfter, out var bodyRule) &&
                bodyAfter == 0 && bodyRule == 0, "Rich Edit paragraph spacing differs from the expected point values.");
            result.Add("TOM measured 0 pt after Body, single line spacing, and at most 3 pt after Title");
            ApplyParagraphStyle("checklist");
            SendLibraryMessage(libraryEditor, 0x0100, 9, 0);
            RequireCanvas(blockData[body].Kind == "checklist" && blockData[body].Depth == 1, "Tab did not indent the checklist.");
            SendLibraryMessage(libraryEditor, 0x0102, '\r', 0);
            RequireCanvas(blockData[body].Kind == "paragraph", "Enter did not exit an empty checklist.");
            InsertTableClick(TableMenuButton, new RoutedEventArgs());
            var table = blockOrder.Single(blockId => blockData[blockId].Kind == "table");
            RequireCanvas(CurrentLibrarySelection()?.Active is { Cell: { Row: 0, Column: 0 } } cell && cell.Id == table,
                "Inserting a table did not focus its first cell.");
            SendLibraryMessage(libraryEditor, 0x0100, 9, 0);
            RequireCanvas(CurrentLibrarySelection()?.Active.Cell == new Cell(0, 1), "Tab did not navigate from A1 to A2.");
            var emptyCell = At(ToNativePosition(new LibraryPoint(table, new Cell(0, 1), 0))!.Value);
            SendLibraryMessage(libraryEditor, 0x0200, 0, (emptyCell with { X = emptyCell.X + 20 }).MousePosition);
            RequireCanvas(tableHoverTarget?.Point == new EditorCommandPoint(table, new Cell(0, 1)),
                "The blank interior of an empty cell should still expose its menu.");
            SendLibraryMessage(libraryEditor, 0x0200, 0, (emptyCell with { X = 1 }).MousePosition);
            RequireCanvas(!TableHoverPopup.IsOpen, "Moving outside the table should hide the affordance.");
            result.Add("Title to Body, empty checklist exit, indentation and Tab navigation inside a new table");

            CreateNote();
            var layoutTitle = blockOrder[0];
            const string layoutTitleText = "Tiêu đề";
            var wrappedText = string.Concat(Enumerable.Repeat("Dòng văn bản tự xuống hàng. ", 35));
            ApplyBatch([
                new WireObject { ["type"] = "replace", ["id"] = layoutTitle, ["start"] = 0, ["end"] = 0, ["text"] = layoutTitleText },
                new WireObject { ["type"] = "paragraph_style", ["id"] = layoutTitle, ["style"] = "title", ["checklist"] = false },
                new WireObject { ["type"] = "split_paragraph", ["id"] = layoutTitle, ["offset"] = layoutTitleText.Length, ["new_id"] = "layout-title-blank" },
                new WireObject { ["type"] = "split_paragraph", ["id"] = "layout-title-blank", ["offset"] = 0, ["new_id"] = "layout-body" },
                new WireObject { ["type"] = "replace", ["id"] = "layout-body", ["start"] = 0, ["end"] = 0, ["text"] = wrappedText },
                new WireObject { ["type"] = "split_paragraph", ["id"] = "layout-body", ["offset"] = wrappedText.Length, ["new_id"] = "layout-blank" },
                new WireObject { ["type"] = "split_paragraph", ["id"] = "layout-blank", ["offset"] = 0, ["new_id"] = "layout-tail" },
                new WireObject { ["type"] = "replace", ["id"] = "layout-tail", ["start"] = 0, ["end"] = 0, ["text"] = "Dòng cuối" },
            ]);
            NativePoint At(int cp) => GetLibraryCanvasPoint(libraryCanvas, cp, out var point) ? point :
                throw new InvalidOperationException("Could not measure the Rich Edit line position.");
            var wrapped = librarySpans[2];
            var firstLine = At(wrapped.Start).Y;
            var secondLine = Enumerable.Range(wrapped.Start + 1, wrapped.End - wrapped.Start - 1)
                .Select(cp => At(cp).Y).First(y => y > firstLine);
            var lastLine = At(wrapped.End - 1).Y;
            var titleBlank = At(librarySpans[1].Start).Y;
            var blankLine = At(librarySpans[3].Start).Y;
            var closingLine = At(librarySpans[4].Start).Y;
            var lineHeight = secondLine - firstLine;
            RequireCanvas(Math.Abs(firstLine - titleBlank - lineHeight) <= 1 &&
                Math.Abs(blankLine - lastLine - lineHeight) <= 1 &&
                Math.Abs(closingLine - blankLine - lineHeight) <= 1,
                "A blank Body paragraph should occupy one visual line.");
            result.Add($"Measured at {GetDpiForWindow(libraryEditor)} DPI in a {EditorSurface.ActualWidth:F0}-DIP editor: " +
                $"{lineHeight}px wrap, {firstLine - titleBlank}px blank after Title, {closingLine - blankLine}px blank after Body");
            RestoreLibraryCaret(layoutTitle);
            ApplyParagraphStyle("heading");
            RequireCanvas(GetLibraryParagraphMetrics(libraryCanvas, librarySpans[0].Start, out var headingAfter, out _) &&
                headingAfter is >= 0 and <= 3, "Heading has too much space after the paragraph.");
            RestoreLibraryCaret("layout-tail");
            ApplyParagraphStyle("numbered");
            RequireCanvas(GetLibraryParagraphMetrics(libraryCanvas, librarySpans[4].Start, out var listAfter, out _) &&
                listAfter == 0 && CurrentLibrarySelection()?.Active.Id == "layout-tail",
                "Numbered list spacing or caret changed after applying its style.");
            ApplyParagraphStyle("checklist");
            MoveLibraryTab(backward: false);
            RequireCanvas(GetLibraryParagraphMetrics(libraryCanvas, librarySpans[4].Start, out var checklistAfter, out _) &&
                checklistAfter == 0 && blockData["layout-tail"].Depth == 1 &&
                CurrentLibrarySelection()?.Active.Id == "layout-tail", "Checklist spacing, indentation or caret was lost.");
            result.Add("TOM measured Heading spacing and 0 pt after numbered and checklist paragraphs");
            SendLibraryMessage(libraryEditor, 0x0102, 'a', 0);
            SendLibraryMessage(libraryEditor, 0x0102, '\r', 0);
            var nextChecklist = blockOrder[^1];
            ChecklistSort.IsChecked = true;
            ArrangeBlocks();
            var checkbox = ToNativePosition(new LibraryPoint("layout-tail", null, 0))!.Value - 2;
            var boxPoint = At(checkbox);
            SendLibraryMessage(libraryEditor, 0x0201, 1, boxPoint.MousePosition);
            SendLibraryMessage(libraryEditor, 0x0202, 0, boxPoint.MousePosition);
            RequireCanvas(blockData["layout-tail"].Checked && librarySegments[^1].Id == "layout-tail" &&
                blockOrder[^1] == nextChecklist && CurrentLibrarySelection()?.Active.Id == "layout-tail",
                "Clicking a checkbox must update storage and move the checked item in the visual order.");
            History(false);
            RequireCanvas(!blockData["layout-tail"].Checked && librarySegments[^1].Id == nextChecklist,
                "Undo must restore the checklist state and its display order.");
            result.Add("Native checkbox click, sorted checklist order, and undo retained the original block order");
            CreateNote();
            var listNote = currentNote!;
            var bullet = blockOrder[0];
            ApplyBatch([
                new WireObject { ["type"] = "paragraph_style", ["id"] = bullet, ["style"] = "bullet", ["checklist"] = false },
                new WireObject { ["type"] = "replace", ["id"] = bullet, ["start"] = 0, ["end"] = 0, ["text"] = "Một" },
                new WireObject { ["type"] = "split_paragraph", ["id"] = bullet, ["offset"] = 3, ["new_id"] = "empty1" },
                new WireObject { ["type"] = "split_paragraph", ["id"] = "empty1", ["offset"] = 0, ["new_id"] = "empty2" },
                new WireObject { ["type"] = "split_paragraph", ["id"] = "empty2", ["offset"] = 0, ["new_id"] = "empty3" },
                new WireObject { ["type"] = "split_paragraph", ["id"] = "empty3", ["offset"] = 0, ["new_id"] = "done" },
                new WireObject { ["type"] = "paragraph_style", ["id"] = "done", ["style"] = (string?)null, ["checklist"] = true },
                new WireObject { ["type"] = "replace", ["id"] = "done", ["start"] = 0, ["end"] = 0, ["text"] = "Xong" },
                new WireObject { ["type"] = "toggle", ["id"] = "done" },
            ]);
            RestoreLibraryCaret("done");
            SendLibraryMessage(libraryEditor, 0x0102, 8, 0);
            RequireCanvas(!blockData.ContainsKey("empty3") && blockData["done"].Checked, "Backspace before checklist");
            History(false);
            RequireCanvas(blockOrder.Count == 5, "Undo empty bullet deletion");
            RestoreLibraryCaret("empty1");
            for (var i = 0; i < 3; i++)
                SendLibraryMessage(libraryEditor, 0x0100, 0x2E, 0);
            RequireCanvas(blockOrder.SequenceEqual(new[] { bullet, "done" }) && blockData["done"].Checked,
                "Repeated Delete must stop at the checked item");
            for (var i = 0; i < 3; i++) History(false);
            RequireCanvas(blockOrder.Count == 5, "Restore empty items before range deletion");
            SelectLibraryCanvas(libraryCanvas, librarySpans[1].Start, librarySpans[4].Start);
            SendLibraryMessage(libraryEditor, 0x0100, 0x2E, 0);
            SetCurrent(null);
            SetCurrent(listNote);
            RequireCanvas(blockOrder.SequenceEqual(new[] { bullet, "done" }) && blockData[bullet].Content?.Text == "Một" &&
                blockData["done"].Checked && blockData["done"].Content?.Text == "Xong", "Empty bullets returned after reopen");
            result.Add("Backspace, undo and persistent deletion of three empty bullets before a checked item");
            CreateNote();
            var blankNote = currentNote!;
            var heading = blockOrder[0];
            RestoreLibraryCaret(heading);
            DispatchLibraryEdit(CanvasCommand.Insert, librarySpans[0].Start, librarySpans[0].Start, "Đầu\r\r\r\rCuối");
            var original = blockOrder.ToArray();
            RequireCanvas(original.Length == 5, "Expected three blank paragraphs");
            RestoreLibraryCaret(original[4]);
            SendLibraryMessage(libraryEditor, 0x0102, 8, 0);
            RequireCanvas(blockOrder.Count == 4 && !blockData.ContainsKey(original[3]), "Backspace before body text");
            History(false);
            SelectLibraryCanvas(libraryCanvas, librarySpans[1].Start, librarySpans[2].Start);
            SendLibraryMessage(libraryEditor, 0x0100, 0x2E, 0);
            RequireCanvas(blockOrder.SequenceEqual(original.Where(id => id != original[1])), "Keep the unselected blank line");
            for (var i = 0; i < 2; i++)
                SendLibraryMessage(libraryEditor, 0x0100, 0x2E, 0);
            SetCurrent(null);
            SetCurrent(blankNote);
            RequireCanvas(blockOrder.SequenceEqual(new[] { heading, original[4] }) &&
                blockData[heading].Content?.Text == "Đầu" && blockData[original[4]].Content?.Text == "Cuối",
                "Blank paragraphs returned after reopen");
            result.Add("Blank paragraphs stay deleted after Backspace, undo, selection, Delete and reopen");
            void VerifyJoin(string prefix, bool backwards, bool emptyTitle = false)
            {
                CreateNote();
                var entry = currentNote!;
                var pos = librarySpans[0].Start;
                var input = emptyTitle ? "\rSau" : $"Đầu\r{prefix}\rSau";
                DispatchLibraryEdit(CanvasCommand.Insert, pos, pos, input);
                var ids = blockOrder.ToArray();
                var leftId = ids[^2];
                var rightId = ids[^1];
                ApplyBatch([new WireObject { ["type"] = "format", ["id"] = rightId, ["start"] = 0, ["end"] = 3, ["style"] = "italic" }]);
                RestoreLibraryCaret(backwards ? rightId : leftId, offset: backwards ? 0 : prefix.Length);
                if (backwards) SendLibraryMessage(libraryEditor, 0x0102, 8, 0);
                else SendLibraryMessage(libraryEditor, 0x0100, 0x2E, 0);
                RequireCanvas(CurrentLibrarySelection()?.Active == new LibraryPoint(leftId, null, prefix.Length)
                    && !blockData.ContainsKey(rightId), $"Caret at join for [{input}], backward={backwards}");
                History(false);
                RequireCanvas(blockOrder.SequenceEqual(ids) && blockData[leftId].Content?.Text == prefix &&
                    blockData[rightId].Content?.Text == "Sau", "Undo restores both paragraphs");
                History(true);
                SetCurrent(null);
                SetCurrent(entry);
                RequireCanvas(blockOrder.SequenceEqual(ids.SkipLast(1)) &&
                    blockData[leftId].Content?.Text == prefix + "Sau" &&
                    blockData[leftId].Content!.Marks.Any(mark => mark.Style == "italic" &&
                        mark.Start == prefix.Length && mark.End == prefix.Length + 3) &&
                    (!emptyTitle || blockData[leftId].Style == "title"), "Reopened join preserves text and formatting");
            }
            foreach (var backwards in new[] { true, false })
            {
                VerifyJoin("Trước😀", backwards);
                VerifyJoin("   ", backwards);
                VerifyJoin("", backwards, emptyTitle: true);
            }
            result.Add("Backspace and Delete join text, spaces and empty titles with caret, undo, redo and reopen");
            if (Environment.GetCommandLineArgs().Contains("--verify-native-performance"))
                result.Add(await MeasureNativeEditProjection());
        }
        catch (Exception error)
        {
            result.Add(error.ToString());
            Environment.ExitCode = 1;
        }
        finally
        {
            File.WriteAllText(Path.Combine(root, "native-library-acceptance.txt"), string.Join(Environment.NewLine, result));
            CloseSession();
            Application.Current.Exit();
        }
    }

    private async Task<string> MeasureNativeEditProjection(int bytes = 130_000)
    {
        CreateNote();
        var block = blockOrder[0];
        const string phrase = "Đề xuất cho dự án tiếng Việt và thử nghiệm 😀\n";
        var phraseBytes = Encoding.UTF8.GetByteCount(phrase);
        var text = string.Concat(Enumerable.Repeat(phrase, bytes / phraseBytes)) + new string('x', bytes % phraseBytes);
        Apply(new WireObject { ["type"] = "replace", ["id"] = block, ["start"] = 0, ["end"] = 0, ["text"] = text });
        var elapsed = new List<double>();
        var acks = new List<double>();
        for (var index = 0; index < 100; index++)
        {
            await Task.Yield();
            var before = revision;
            SelectLibraryCanvas(libraryCanvas, librarySpans[0].End, librarySpans[0].End);
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            SendLibraryMessage(libraryEditor, 0x0102, 'a', 0);
            elapsed.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            FlushTyping();
            acks.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            if (revision != before + 1) throw new InvalidOperationException("Native benchmark edit did not commit.");
        }
        var entry = currentNote!;
        History(false);
        if (blockData[block].Content!.Text != text + new string('a', 99))
            throw new InvalidOperationException("Undo lost an edit.");
        History(true);
        SetCurrent(null);
        SetCurrent(entry);
        if (blockData[block].Content!.Text != text + new string('a', 100))
            throw new InvalidOperationException("Reopened note differs from acknowledged text.");
        return $"Native paragraph ({bytes:N0} UTF-8 bytes), ACK {Summary(acks)}, edit→projection {Summary(elapsed)}";
    }

    private string ReadNativeTestField(string id, Cell? cell = null)
    {
        var index = Array.FindIndex(librarySegments, segment => segment.Id == id && segment.Cell == cell);
        var span = librarySpans[index];
        return ReadNativeTestRange(span.Start, span.End);
    }

    private string ReadNativeTestRange(int start, int end)
    {
        if (!GetLibraryRangeText(libraryCanvas, start, end, out var text))
            throw new InvalidOperationException("Could not read the rendered Rich Edit range.");
        try { return text == 0 ? "" : Marshal.PtrToStringBSTR(text); }
        finally { Marshal.FreeBSTR(text); }
    }

    private string ReadNativePrefix(string id)
    {
        var index = Array.FindIndex(librarySegments, segment => segment.Id == id && segment.Cell is null);
        return ReadNativeTestRange(index == 0 ? 0 : librarySpans[index - 1].End, librarySpans[index].Start);
    }

    private (float Points, bool Bold) ReadNativeFont(string id, int offset)
    {
        if (ToNativePosition(new LibraryPoint(id, null, offset)) is not { } position ||
            !GetLibraryRangeFont(libraryCanvas, position, out var size, out var bold))
            throw new InvalidOperationException("Could not read the Rich Edit character format.");
        return (size, bold == -1);
    }

    [DllImport("user32.dll", EntryPoint = "GetFocus")]
    private static extern nint GetEditorFocus();

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLibraryRangeText(nint canvas, int start, int end, out nint text);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLibraryRangeFont(nint canvas, int position, out float size, out int bold);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool HasLibraryEmbeddedObject(nint canvas, int position);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool VerifyLibraryImeDraft(nint canvas, string text);

#endif

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern nint CreateLibraryCanvas(nint editor, NativeEdit edit, [MarshalAs(UnmanagedType.Bool)] bool diagnostics);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LoadLibraryCanvas(nint canvas, byte[] rtf, int length, string marker,
        int segments, [Out] NativeSpan[] spans);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReplaceLibraryText(nint canvas, int segment, int start, int end, string text,
        [Out] NativeSpan[] spans);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern void SelectLibraryCanvas(nint canvas, int anchor, int active);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern void CloseLibraryCanvas(nint canvas);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLibraryCanvasSelection(nint canvas, out NativeSpan selection);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLibraryCanvasPoint(nint canvas, int position, out NativePoint point);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLibraryParagraphMetrics(nint canvas, int position, out float after, out int rule);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendLibraryMessage(nint window, uint message, nuint parameter, nint value);
}
