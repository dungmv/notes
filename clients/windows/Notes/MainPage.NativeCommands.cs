using Microsoft.UI.Xaml;

namespace Notes;

public sealed partial class MainPage
{
    private readonly Dictionary<string, LibrarySelection> savedLibrarySelections = [];

    private LibrarySelection? CurrentLibrarySelection() =>
        libraryCanvas != 0 && GetLibraryCanvasSelection(libraryCanvas, out var span)
            ? ToLibrarySelection(span.Start, span.End) : null;

    private bool RestoreLibrarySelection(LibrarySelection selection, bool focus = true)
    {
        if (libraryCanvas == 0 || ToNativePosition(selection.Anchor) is not int anchor ||
            ToNativePosition(selection.Active) is not int caret) return false;
        SelectLibraryCanvas(libraryCanvas, anchor, caret);
        if (focus)
        {
            NativeRichEditHost.SetFocus(libraryEditor);
            SendLibraryMessage(libraryEditor, 0x00B7, 0, 0); // EM_SCROLLCARET
        }
        UpdateEditorCommands();
        return true;
    }

    private void RestoreLibraryCaret(string id, Cell? cell = null, int offset = 0)
    {
        var caret = new LibraryPoint(id, cell, offset);
        RestoreLibrarySelection(new LibrarySelection(caret, caret));
    }

    private bool ApplyLibraryCommand(object operation, string id, Cell? cell = null, int offset = 0)
    {
        if (libraryCanvas == 0) return false;
        var before = CurrentLibrarySelection();
        var point = new LibraryPoint(id, cell, offset);
        CommitLibraryOperations([operation], before, new LibrarySelection(point, point));
        FocusEditor();
        return true;
    }

    private (LibrarySelection Selection, int From, int To)? LibraryCommandRange()
    {
        if (libraryCanvas == 0 || ReadOnlyNote || libraryComposing ||
            CurrentLibrarySelection() is not { } selection ||
            ToNativePosition(selection.Anchor) is not int start || ToNativePosition(selection.Active) is not int end)
            return null;
        return (selection, Math.Min(start, end), Math.Max(start, end));
    }

    private bool FormatLibrarySelection(string style)
    {
        if (libraryCanvas == 0) return false;
        if (LibraryCommandRange() is not { } range) return true;
        var operations = new List<object>();
        for (var index = 0; index < librarySpans.Length; index++)
        {
            var segment = librarySegments[index];
            if (segment.Text is not { } text) continue;
            var start = ClampCaret(text, Math.Max(0, range.From - librarySpans[index].Start));
            var end = ClampCaret(text, Math.Max(0, range.To - librarySpans[index].Start));
            if (start < end)
                operations.Add(new WireObject { ["type"] = "format", ["id"] = segment.Id, ["cell"] = segment.Cell, ["start"] = start, ["end"] = end, ["style"] = style });
        }
        if (operations.Count == 0) Report("Bôi đen văn bản để định dạng.");
        else CommitLibraryOperations([.. operations], range.Selection, range.Selection);
        NativeRichEditHost.SetFocus(libraryEditor);
        return true;
    }

    private bool StyleLibraryParagraphs(string style)
    {
        if (libraryCanvas == 0) return false;
        if (LibraryCommandRange() is not { } range) return true;
        var blocks = librarySegments.Select((segment, index) => (segment, span: librarySpans[index]))
            .Where(item => item.segment.Cell is null && !item.segment.Embed &&
                (range.From == range.To ? item.segment.Id == range.Selection.Active.Id
                    : item.span.Start < range.To && item.span.End >= range.From))
            .Select(item => blockData[item.segment.Id]).ToArray();
        if (blocks.Length != 0)
        {
            var checklist = style == "checklist" && blocks.Any(block => block.Kind != "checklist");
            CommitLibraryOperations(blocks.Select(block => (object)new WireObject { ["type"] = "paragraph_style",
                ["id"] = block.Id, ["style"] = style is "body" or "checklist" ? null : style, ["checklist"] = checklist }).ToArray(),
                range.Selection, range.Selection);
        }
        NativeRichEditHost.SetFocus(libraryEditor);
        return true;
    }

    private bool HandleLibraryShortcut(string shortcut)
    {
        switch (shortcut)
        {
            case "-B": Run(() => Format("bold")); break;
            case "-I": Run(() => Format("italic")); break;
            case "-U": Run(() => Format("underline")); break;
            case "+L":
                if (!ReadOnlyNote && CurrentLibrarySelection()?.Active is { Cell: null } point &&
                    blockData[point.Id].Content is not null)
                    Run(() => ToggleLibraryChecklist(point.Id));
                break;
            case "+F": OpenEditorFind(global: true); break;
            case "-F": OpenEditorFind(global: false); break;
            case "-N": DispatcherQueue.TryEnqueue(() => Run(CreateNote)); break;
            case "-K":
                if (LibraryCommandRange() is { } range && range.Selection.Active.Cell is null &&
                    range.Selection.Active.Id == range.Selection.Anchor.Id &&
                    blockData[range.Selection.Active.Id].Content is not null)
                    _ = ShowLinkPicker(range.Selection.Active.Id, Math.Min(range.Selection.Anchor.Offset, range.Selection.Active.Offset),
                        Math.Max(range.Selection.Anchor.Offset, range.Selection.Active.Offset));
                break;
            default: return false;
        }
        return true;
    }

    private void ToggleLibraryChecklist(string id)
    {
        var before = CurrentLibrarySelection();
        var point = new LibraryPoint(id, null, before?.Active.Id == id ? before.Active.Offset : 0);
        var after = new LibrarySelection(point, point);
        var operation = blockData[id].Kind == "checklist"
            ? (object)new WireObject { ["type"] = "toggle", ["id"] = id }
            : new WireObject { ["type"] = "paragraph_style", ["id"] = id, ["style"] = (string?)null, ["checklist"] = true };
        CommitLibraryOperations([operation], before, after);
    }

    private bool MoveLibraryTab(bool backward)
    {
        if (CurrentLibrarySelection() is not { } selection || libraryComposing) return false;
        var point = selection.Active;
        if (point.Cell is not null)
        {
            var index = Array.FindIndex(librarySegments, segment => segment.Id == point.Id && segment.Cell == point.Cell);
            var nextIndex = index + (backward ? -1 : 1);
            if (nextIndex >= 0 && nextIndex < librarySegments.Length)
            {
                var next = librarySegments[nextIndex];
                if (!next.Embed) RestoreLibraryCaret(next.Id, next.Cell, backward ? next.Text!.Length : 0);
            }
            return true;
        }
        if (ReadOnlyNote || blockData[point.Id].Kind != "checklist") return false;
        Run(() => CommitLibraryOperations([new WireObject { ["type"] = "indent", ["id"] = point.Id,
            ["delta"] = backward ? -1 : 1 }], selection, selection));
        return true;
    }

    private bool FindLibraryNext(string query)
    {
        if (libraryCanvas == 0) return false;
        var matches = librarySegments.Where(segment => !segment.Embed)
            .SelectMany(segment => offline!.Call<TextMatch[]>(new WireObject { ["type"] = "find_in_text", ["text"] = segment.Text, ["query"] = query })
                .Select(match => (segment.Id, segment.Cell, Match: match))).ToArray();
        if (matches.Length == 0)
        {
            Report("Không tìm thấy trong ghi chú.");
            return true;
        }
        var index = Array.FindIndex(matches, item => lastMatch ==
            (item.Id, item.Cell, item.Match.Start, item.Match.End, query));
        var match = matches[(index + 1) % matches.Length];
        lastMatch = (match.Id, match.Cell, match.Match.Start, match.Match.End, query);
        RestoreLibrarySelection(new LibrarySelection(new LibraryPoint(match.Id, match.Cell, match.Match.Start),
            new LibraryPoint(match.Id, match.Cell, match.Match.End)));
        return true;
    }
}
