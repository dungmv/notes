#if DEBUG
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Xaml;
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

    private enum CanvasCommand { Insert, Undo, Redo, DeleteForward, DeleteBackward }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void NativeEdit(CanvasCommand command, int anchor, int active, nint text);

    private static readonly bool libraryCanvasEnabled =
        Environment.GetCommandLineArgs().Contains("--native-library-canvas");
    private nint libraryModule;
    private nint libraryEditor;
    private nint libraryCanvas;
    private NativeEdit? libraryEditCallback;
    private LibrarySegment[] librarySegments = [];
    private NativeSpan[] librarySpans = [];
    private (string Id, Cell? Cell, int Offset)? libraryCaret;

    private bool TryProjectLibraryCanvas()
    {
        if (!libraryCanvasEnabled || prototypeMode || currentNote is not { Locked: false } ||
            blockOrder.Count == 0 || offline is null || App.MainWindow is not { } window)
            return false;
        try
        {
            if (libraryCanvas == 0)
            {
                libraryModule = NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, "msftedit.dll"));
                libraryEditor = NativeRichEditProbe.CreateVisible(WinRT.Interop.WindowNative.GetWindowHandle(window));
                libraryEditCallback = ApplyLibraryCanvasEdit;
                libraryCanvas = CreateLibraryCanvas(libraryEditor, libraryEditCallback);
                if (libraryCanvas == 0)
                    throw new InvalidOperationException("Unable to attach the native library canvas.");
            }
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
            if (libraryCaret is { } caret)
            {
                var index = Array.FindIndex(segments, span => span.Id == caret.Id && span.Cell == caret.Cell);
                if (index >= 0)
                {
                    var span = spans[index];
                    var position = span.Start + Math.Clamp(caret.Offset, 0, span.End - span.Start);
                    SelectLibraryCanvas(libraryCanvas, position, position);
                }
            }
            EditorScroll.Visibility = Visibility.Collapsed;
            PlaceLibraryCanvas();
            return true;
        }
        catch (Exception error)
        {
            // Leave the existing editor usable when the optional bridge or fixture cannot be projected.
            ReleaseLibraryCanvas();
            try
            {
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "native-library-canvas.txt"), error + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return false;
        }
    }

    private (byte[] Rtf, LibrarySegment[] Segments) BuildLibraryRtf(string marker)
    {
        var rtf = new StringBuilder(@"{\rtf1\ansi\uc1\deff0{\fonttbl{\f0 Segoe UI;}}\f0\fs24");
        var segments = new List<LibrarySegment>();
        void Boundary() => rtf.Append(@"{\v ").Append(marker).Append('}');
        void Content(Block block, Cell? cell, RichText text)
        {
            Boundary();
            AppendRtfText(rtf, text);
            Boundary();
            segments.Add(new LibrarySegment(block.Id, cell, text.Text));
        }
        foreach (var id in blockOrder)
        {
            var block = blockData[id];
            if (block.Rows is { } rows)
            {
                for (var row = 0; row < rows.Length; row++)
                {
                    rtf.Append(@"\trowd\trgaph96");
                    for (var column = 0; column < rows[row].Length; column++)
                        rtf.Append(@"\cellx").Append((column + 1) * 2000);
                    for (var column = 0; column < rows[row].Length; column++)
                    {
                        rtf.Append(@"\pard\intbl ");
                        Content(block, new Cell(row, column), rows[row][column]);
                        rtf.Append(@"\cell ");
                    }
                    rtf.Append(@"\row ");
                }
                continue;
            }

            rtf.Append(@"\pard ");
            if (block.Content is { } richText)
            {
                if (block.Kind == "checklist")
                    rtf.Append(block.Checked ? @"\u9745? " : @"\u9744? ");
                rtf.Append(block.Style switch
                {
                    "title" => @"\fs40\b ",
                    "heading" => @"\fs32\b ",
                    "subheading" => @"\fs28\b ",
                    "bullet" => @"\u8226? ",
                    "dashed" => "- ",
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
                    AppendRtfText(rtf, new RichText(block.Label ?? "Liên kết ghi chú", []));
                    rtf.Append("}}");
                }
                else if (block.Kind == "image")
                {
                    var image = offline!.Call<ImageDataDto>(new { type = "image_data", id = block.AttachmentId });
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

    private static void AppendRtfText(StringBuilder rtf, RichText value)
    {
        var boundaries = value.Marks.SelectMany(mark => new[] { mark.Start, mark.End })
            .Append(0).Append(value.Text.Length).Distinct().Order().ToArray();
        for (var index = 0; index < boundaries.Length - 1; index++)
        {
            var from = boundaries[index];
            var to = boundaries[index + 1];
            rtf.Append('{');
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

    private void ApplyLibraryCanvasEdit(CanvasCommand command, int anchor, int activePosition, nint nativeText)
    {
        Run(() =>
        {
            ResetAutoLock();
            if (ReadOnlyNote || dialogOpen || libraryCanvas == 0) return;
            if (command is CanvasCommand.Undo or CanvasCommand.Redo)
            {
                History(command == CanvasCommand.Redo);
                return;
            }
            var text = Marshal.PtrToStringUni(nativeText) ?? "";
            var from = Math.Min(anchor, activePosition);
            var to = Math.Max(anchor, activePosition);
            var operations = new List<object>();
            var needsInsertion = text.Length != 0;
            for (var index = 0; index < librarySegments.Length; index++)
            {
                var span = librarySpans[index];
                var segment = librarySegments[index];
                if (segment.Embed)
                {
                    if ((from < to && from < span.End && to > span.Start) ||
                        (from == to && command == CanvasCommand.DeleteForward && from == span.Start))
                        operations.Add(new { type = "remove_embed", id = segment.Id });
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
                var insert = needsInsertion && (end > start || from == to && from >= span.Start && from <= span.End);
                if (!insert && start == end)
                    continue;
                var replacement = insert ? text : "";
                if (insert || operations.Count == 0)
                    libraryCaret = (segment.Id, segment.Cell, start + replacement.Length);
                operations.Add(new { type = "replace", id = segment.Id, cell = segment.Cell, start, end, text = replacement });
                needsInsertion &= !insert;
            }
            if (operations.Count != 0 && !needsInsertion)
                ApplyBatch([.. operations]);
        });
    }

    private void PlaceLibraryCanvas()
    {
        if (libraryEditor == 0 || EditorSurface.XamlRoot is not { Content: { } root } xamlRoot)
            return;
        var origin = EditorSurface.TransformToVisual(root).TransformPoint(new Point(0, 0));
        var scale = xamlRoot.RasterizationScale;
        const uint noActivate = 0x0010;
        const uint show = 0x0040;
        const uint hide = 0x0080;
        NativeRichEditProbe.SetWindowPos(libraryEditor, 0,
            (int)Math.Round(origin.X * scale), (int)Math.Round(origin.Y * scale),
            (int)Math.Round(EditorSurface.ActualWidth * scale), (int)Math.Round(EditorSurface.ActualHeight * scale),
            noActivate | (dialogOpen ? hide : show));
    }

    private void ReleaseLibraryCanvas()
    {
        if (libraryCanvas != 0) CloseLibraryCanvas(libraryCanvas);
        if (libraryEditor != 0) NativeRichEditProbe.DestroyWindow(libraryEditor);
        if (libraryModule != 0) NativeLibrary.Free(libraryModule);
        if (libraryEditor != 0) EditorScroll.Visibility = Visibility.Visible;
        libraryCanvas = libraryEditor = libraryModule = 0;
        libraryEditCallback = null;
        librarySegments = [];
        librarySpans = [];
        libraryCaret = null;
    }

    private void VerifyLibraryCanvas(string root)
    {
        var result = new List<string>();
        static void RequireCanvas(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
        }
        try
        {
            RequireCanvas(libraryCanvasEnabled, "Run with --native-library-canvas to enable the native editor.");
            CreateNote();
            RequireCanvas(libraryCanvas != 0, "Empty note did not mount the native canvas.");
            var first = blockOrder[0];
            var firstText = "Trước bảng";
            ApplyBatch([
                new { type = "replace", id = first, start = 0, end = 0, text = firstText },
                new
                {
                    type = "insert_at", id = first, start = firstText.Length, end = firstText.Length,
                    tail_id = "body-after",
                    block = new { id = "body-table", kind = "table", rows = new[]
                    {
                        new[] { new RichText("A1 Tiếng Việt 😀", [new Mark(0, 2, "bold")]), new RichText("A2", []) },
                        new[] { new RichText("B1", []), new RichText("B2", []) },
                    } },
                },
                new { type = "replace", id = "body-after", start = 0, end = 0, text = "Sau bảng" },
            ]);
            var tail = blockOrder[^1];
            Apply(new
            {
                type = "insert_at", id = tail, start = "Sau bảng".Length, end = "Sau bảng".Length,
                tail_id = "link-tail",
                block = new { id = "body-link", kind = "note_link", note_id = currentNote!.Id, label = "Thẻ liên kết" },
            });
            var png = Convert.ToBase64String(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "M1", "pixel.png")));
            var beforeImage = revision;
            Commit(() => offline!.Call<EditorUpdate>(new
                { type = "paste_image", revision = beforeImage, id = "link-tail", start = 0, end = 0, png }));
            RequireCanvas(libraryCanvas != 0 && librarySegments.Count(span => span.Cell is not null) == 4 &&
                librarySegments.Count(span => span.Embed) == 2, "Mixed snapshot did not mount in the main editor.");
            result.Add("Mixed note projected from the main editor snapshot");

            var cellIndex = Array.FindIndex(librarySegments, span => span.Id == "body-table" && span.Cell == new Cell(0, 0));
            var caret = librarySpans[cellIndex].End;
            var beforeEdit = revision;
            SelectLibraryCanvas(libraryCanvas, caret, caret);
            SendLibraryMessage(libraryEditor, 0x0102, '!', 0);
            RequireCanvas(libraryCanvas != 0 && revision == beforeEdit + 1 &&
                blockData["body-table"].Rows![0][0].Text == "A1 Tiếng Việt 😀!",
                "Native typing did not commit the exact table cell.");
            History(false);
            RequireCanvas(libraryCanvas != 0 && revision == beforeEdit + 2 &&
                blockData["body-table"].Rows![0][0].Text == "A1 Tiếng Việt 😀",
                "Main editor undo did not restore the exact table cell.");
            result.Add("Native WM_CHAR in A1 and main Rust undo");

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
            var note = offline!.Call<NoteItem[]>(new { type = "find", query = firstText }).Single(item => item.Id == id);
            SetCurrent(note);
            RequireCanvas(libraryCanvas != 0 && librarySegments.Count(span => span.Embed) == 2 &&
                blockData["body-table"].Rows![0][0].Text == "A1 Tiếng Việt 😀", "Reopening the main note lost data.");
            result.Add("Main editor reopened the exact note after undo");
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

    [DllImport("NotesRichEditProbe.dll", ExactSpelling = true)]
    private static extern nint CreateLibraryCanvas(nint editor, NativeEdit edit);

    [DllImport("NotesRichEditProbe.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LoadLibraryCanvas(nint canvas, byte[] rtf, int length, string marker,
        int segments, [Out] NativeSpan[] spans);

    [DllImport("NotesRichEditProbe.dll", ExactSpelling = true)]
    private static extern void SelectLibraryCanvas(nint canvas, int anchor, int active);

    [DllImport("NotesRichEditProbe.dll", ExactSpelling = true)]
    private static extern void CloseLibraryCanvas(nint canvas);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendLibraryMessage(nint window, uint message, nuint parameter, nint value);
}
#endif
