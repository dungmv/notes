using System.Net;
using System.Text;
using Windows.ApplicationModel.DataTransfer;

namespace Notes;

public sealed partial class MainPage
{
    private async Task PasteLibraryContent(NativeSpan selection, DataPackageView? data = null)
    {
        var note = currentNote?.Id;
        var expected = revision;
        var canvas = libraryCanvas;
        try
        {
            var clipboard = data ?? Clipboard.GetContent();
            if (clipboard.Contains(StandardDataFormats.Bitmap) && CurrentLibrarySelection() is { } bookmark &&
                bookmark.Anchor.Id == bookmark.Active.Id && bookmark.Anchor.Cell is null &&
                blockData[bookmark.Anchor.Id].Content is not null && !loadingImage)
            {
                loadingImage = true;
                try
                {
                    var png = await EncodeClipboardPng(clipboard);
                    if (!StillSelected()) return;
                    var id = bookmark.Anchor.Id;
                    var index = blockOrder.IndexOf(id);
                    Commit(() =>
                    {
                        var update = offline!.Call<EditorUpdate>(new WireObject { ["type"] = "paste_image", ["revision"] = expected, ["id"] = id,
                            ["start"] = Math.Min(bookmark.Anchor.Offset, bookmark.Active.Offset),
                            ["end"] = Math.Max(bookmark.Anchor.Offset, bookmark.Active.Offset), ["png"] = png });
                        var tail = update.Patches.SingleOrDefault(patch => patch.Index == index + 2 && patch.Block?.Content is not null);
                        var point = new LibraryPoint(tail?.Block?.Id ?? id, null, 0);
                        librarySelection = new LibrarySelection(point, point);
                        libraryUndo.Push(new LibraryHistory(bookmark, librarySelection));
                        libraryRedo.Clear();
                        return update;
                    });
                }
                finally { loadingImage = false; }
                return;
            }
            if (!clipboard.Contains(StandardDataFormats.Text)) return;
            var text = await clipboard.GetTextAsync();
            if (string.IsNullOrEmpty(text) || !StillSelected()) return;
            DispatchLibraryEdit(CanvasCommand.Insert, selection.Start, selection.End,
                text.Replace("\r\n", "\r").Replace('\n', '\r'));
        }
        catch (Exception error) { Report(error.Message); }

        bool StillSelected() => canvas == libraryCanvas && note == currentNote?.Id && expected == revision &&
            !libraryComposing && !ReadOnlyNote && GetLibraryCanvasSelection(canvas, out var current) && selection == current;
    }

    private (string Text, string Html) BuildLibraryClipboard(int from, int to)
    {
        var selected = librarySegments.Select((segment, index) => (segment, span: librarySpans[index]))
            .Where(item => from < item.span.End && to > item.span.Start ||
                item.span.Start == item.span.End && from <= item.span.Start && to >= item.span.End);
        var plain = new List<string>();
        var html = new StringBuilder();

        foreach (var group in selected.GroupBy(item => item.segment.Id))
        {
            var block = blockData[group.Key];
            if (block.Rows is { } rows)
            {
                var left = group.Min(item => item.segment.Cell!.Column);
                var right = group.Max(item => item.segment.Cell!.Column);
                html.Append("<table><tbody>");
                foreach (var row in group.GroupBy(item => item.segment.Cell!.Row))
                {
                    var columns = row.ToDictionary(item => item.segment.Cell!.Column, item => item.span);
                    var rowText = new string[right - left + 1];
                    html.Append("<tr>");
                    for (var column = left; column <= right; column++)
                    {
                        html.Append("<td>");
                        if (columns.TryGetValue(column, out var span))
                            rowText[column - left] = AppendClipboardText(html, rows[row.Key][column], span, from, to);
                        html.Append("</td>");
                    }
                    html.Append("</tr>");
                    plain.Add(string.Join('\t', rowText));
                }
                html.Append("</tbody></table>");
                continue;
            }
            html.Append("<p>");
            if (block.Content is { } content)
                plain.Add(AppendClipboardText(html, content, group.First().span, from, to));
            else
            {
                var label = block.Kind == "image" ? "[Ảnh]" : LibraryLinkLabel(block);
                plain.Add(label);
                html.Append(WebUtility.HtmlEncode(label));
            }
            html.Append("</p>");
        }

        return (string.Join("\r\n", plain), html.ToString());
    }

    private static string AppendClipboardText(StringBuilder html, RichText text, NativeSpan span, int from, int to)
    {
        var start = ClampCaret(text.Text, Math.Max(0, from - span.Start));
        var end = ClampCaret(text.Text, Math.Max(0, to - span.Start));
        var boundaries = text.Marks.SelectMany(mark => new[] { mark.Start, mark.End })
            .Where(offset => offset > start && offset < end).Append(start).Append(end).Distinct().Order().ToArray();
        for (var index = 0; index < boundaries.Length - 1; index++)
        {
            var left = boundaries[index];
            var right = boundaries[index + 1];
            var tags = text.Marks.Where(mark => mark.Start <= left && mark.End >= right)
                .Select(mark => mark.Style switch
                {
                    "bold" => "strong",
                    "italic" => "em",
                    "underline" => "u",
                    "strikethrough" => "s",
                    _ => "",
                }).Where(tag => tag.Length > 0).Distinct().ToArray();
            foreach (var tag in tags) html.Append('<').Append(tag).Append('>');
            html.Append(WebUtility.HtmlEncode(text.Text[left..right])
                .Replace("\r\n", "<br>").Replace("\n", "<br>").Replace("\r", "<br>"));
            foreach (var tag in tags.Reverse()) html.Append("</").Append(tag).Append('>');
        }
        return text.Text[start..end];
    }
}
