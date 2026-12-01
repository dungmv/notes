#if DEBUG
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Streams;

namespace Notes;

internal sealed class RichEditPrototype : Window
{
    private const string Fixture = """
        {\rtf1\ansi\uc1\deff0{\fonttbl{\f0 Segoe UI;}}\f0\fs24
        Tr\u432?\u7899?c b\u7843?ng\par
        \trowd\trgaph108\cellx2300\cellx4600
        \pard\intbl \b A1\b0  Ti\u7871?ng Vi\u7879?t \u-10179?\u-8704?\cell
        \pard\intbl A2\cell\row
        \trowd\trgaph108\cellx2300\cellx4600
        \pard\intbl B1\cell\pard\intbl B2\cell\row
        \pard Sau b\u7843?ng\par
        \u9744? Checklist\par
        {{IMAGE}}\par
        {\field{\*\fldinst HYPERLINK "notes://note/prototype"}{\fldrslt Th\u7867? li\u234?n k\u7871?t}}\par
        }
        """;

    private readonly RichEditBox editor = new() { AcceptsReturn = true };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };

    public RichEditPrototype()
    {
        Title = "Notes · Rich Edit prototype";
        AutomationProperties.SetName(editor, "Canvas thử nghiệm");
        var reload = new Button { Content = "Nạp fixture" };
        reload.Click += async (_, _) => await LoadFixture();
        var inspect = new Button { Content = "Ghi kết quả" };
        inspect.Click += async (_, _) =>
        {
            try { await WriteReport(); }
            catch (Exception error) { status.Text = error.ToString(); }
        };
        var verify = new Button { Content = "Thử sửa và hoàn tác" };
        verify.Click += async (_, _) =>
        {
            try { await Verify(); }
            catch (Exception error) { WriteError(error); }
        };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        actions.Children.Add(reload);
        actions.Children.Add(inspect);
        actions.Children.Add(verify);
        var layout = new Grid { Padding = new Thickness(16), RowSpacing = 8 };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.Children.Add(actions);
        Grid.SetRow(status, 1);
        layout.Children.Add(status);
        Grid.SetRow(editor, 2);
        layout.Children.Add(editor);
        editor.SelectionChanged += (_, _) =>
            status.Text = $"UTF-16 {editor.Document.Selection.StartPosition}–{editor.Document.Selection.EndPosition}";
        editor.Loaded += async (_, _) => await LoadFixture();
        Content = layout;
    }

    private async Task LoadFixture()
    {
        try
        {
            await LoadDocument();
            await WriteReport();
        }
        catch (Exception error) { WriteError(error); }
    }

    internal static byte[] FixtureBytes()
    {
        var png = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "M1", "pixel.png"));
        var picture = $@"{{\pict\pngblip\picw1\pich1\picwgoal600\pichgoal600 {Convert.ToHexString(png)}}}";
        return Encoding.ASCII.GetBytes(Fixture.Replace("{{IMAGE}}", picture));
    }

    private async Task LoadDocument()
    {
        using var input = new InMemoryRandomAccessStream();
        using var writer = new DataWriter(input);
        writer.WriteBytes(FixtureBytes());
        await writer.StoreAsync();
        writer.DetachStream();
        input.Seek(0);
        editor.Document.LoadFromStream(TextSetOptions.FormatRtf, input);
    }

    private async Task Verify()
    {
        await LoadDocument();
        var document = editor.Document;
        var before = Find("Trước bảng");
        var after = Find("Sau bảng");
        const string firstCell = "A1 Tiếng Việt 😀";
        var cell = Find(firstCell);
        Find("A2");
        Find("B1");
        Find("B2");
        var messages = new List<string>
        {
            ProbeTomInterface(document, new Guid("C241F5E0-7206-11D8-A2C7-00A0D1D6C6B3"), "ITextDocument2"),
            ProbeTomInterface(document.Selection, new Guid("C241F5E2-7206-11D8-A2C7-00A0D1D6C6B3"), "ITextRange2"),
            ProbeSelection((before.StartPosition + 2, cell.StartPosition + 2)),
            ProbeSelection((cell.StartPosition + 2, after.StartPosition + 2)),
            ProbeSelection((cell.StartPosition + 1, cell.StartPosition + 2)),
        };
        var exactStart = before.StartPosition + 2;
        var exactEnd = cell.StartPosition + 2;
        var exactRange = document.GetRange(exactStart, exactEnd);
        Require((exactRange.StartPosition, exactRange.EndPosition) == (exactStart, exactEnd),
            "Range độc lập giữ hai đầu của vùng chọn xuyên ô.");
        messages.Add($"WinUI GetRange độc lập giữ {exactStart}–{exactEnd}.");
        var selected = (before.StartPosition + 2, after.StartPosition + 2);
        var bold = document.GetRange(cell.StartPosition, cell.StartPosition + 2).CharacterFormat.Bold;
        Require(bold == FormatEffect.On, "Ô A1 giữ in đậm trên hai ký tự.");

        var cellEnd = cell.EndPosition;
        document.GetRange(cellEnd, cellEnd).Text = "!";
        Find(firstCell + "!");
        messages.AddRange(VerifyStore(firstCell, cellEnd - cell.StartPosition,
            exactRange.StartPosition - before.StartPosition, exactRange.EndPosition - cell.StartPosition));
        var editedSelection = (selected.Item1, Find("Sau bảng").StartPosition + 2);
        messages.Add(ProbeSelection(editedSelection));
        document.Selection.Text = "X";
        document.GetText(TextGetOptions.NoHidden, out var edited);
        messages.Add($"Thay vùng chọn native {editedSelection.Item1}–{editedSelection.Item2}: {DescribeText(edited)}");
        await LoadDocument();
        messages.Add("Nạp lại RTF và phục hồi vùng chọn. " + ProbeSelection(selected));
        messages.AddRange(NativeRichEditProbe.Run(WinRT.Interop.WindowNative.GetWindowHandle(this), FixtureBytes()));
        await WriteReport(string.Join(Environment.NewLine, messages));
    }

    private static string ProbeTomInterface(object projected, Guid iid, string name)
    {
        if (projected is not WinRT.IWinRTObject native)
            return $"WinUI không trả về WinRT object cho {name}.";
        var result = Marshal.QueryInterface(native.NativeObject.ThisPtr, in iid, out var pointer);
        if (pointer != IntPtr.Zero)
            Marshal.Release(pointer);
        GC.KeepAlive(projected);
        return $"WinUI QueryInterface({name}) = 0x{result:X8}.";
    }

    private static List<string> VerifyStore(string firstCell, int offset, int headStart, int cellEnd)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "rich-edit-store-" + Guid.NewGuid().ToString("N"));
        string note;
        using (var store = OfflineSession.Open(directory, null))
        {
            note = store.Call<string>(new { type = "create_note", folder = "inbox" });
            var state = store.Call<EditorSnapshot>(new { type = "open_note", id = note });
            var first = state.Blocks[0].Id;
            var update = store.Apply(state.Revision,
            [
                new { type = "replace", id = first, start = 0, end = 0, text = "Trước bảng" },
                new
                {
                    type = "insert_at", id = first, start = "Trước bảng".Length, end = "Trước bảng".Length,
                    tail_id = "after",
                    block = new
                    {
                        id = "table", kind = "table",
                        rows = new[]
                        {
                            new[] { new RichText(firstCell, [new Mark(0, 2, "bold")]), new RichText("A2", []) },
                            new[] { new RichText("B1", []), new RichText("B2", []) },
                        },
                    },
                },
                new { type = "replace", id = "after", start = 0, end = 0, text = "Sau bảng" },
            ], external: false);
            store.Apply(update.Revision,
            [
                new { type = "replace", id = "table", cell = new Cell(0, 0), start = offset, end = offset, text = "!" },
            ], external: false);
        }
        using var reopened = OfflineSession.Open(directory, null);
        var saved = reopened.Call<EditorSnapshot>(new { type = "open_note", id = note });
        Require(saved.Blocks[1].Rows?[0][0].Text == firstCell + "!", "Mở lại đúng ô (0,0).");
        var head = saved.Blocks[0];
        var tail = saved.Blocks[2];
        var removed = reopened.Apply(saved.Revision,
        [
            new { type = "replace", id = head.Id, start = 2, end = "Trước bảng".Length, text = "X" },
            new { type = "remove_embed", id = "table" },
            new { type = "replace", id = tail.Id, start = 0, end = 2, text = "" },
            new { type = "merge_previous", id = tail.Id },
        ], external: false);
        Require(removed.Revision == saved.Revision + 1 &&
            removed.Patches.Any(patch => patch.Type == "delete" && patch.Id == "table"),
            "Thay vùng xuyên bảng bằng một batch.");
        var undone = reopened.History(removed.Revision, redo: false);
        var restored = undone.Patches.Single(patch => patch.Block?.Id == "table").Block?.Rows;
        Require(restored is { Length: 2 } && restored.All(row => row.Length == 2) &&
            restored[0][0].Text == firstCell + "!" && restored[0][0].Marks.SequenceEqual([new Mark(0, 2, "bold")]),
            "Undo một lần khôi phục bảng và marks.");
        var partial = reopened.Apply(undone.Revision,
        [
            new { type = "replace", id = head.Id, start = headStart, end = "Trước bảng".Length, text = "X" },
            new { type = "replace", id = "table", cell = new Cell(0, 0), start = 0, end = cellEnd, text = "" },
        ], external: false);
        var changedHead = partial.Patches.Single(patch => patch.Block?.Id == head.Id).Block?.Content;
        var changedCells = partial.Patches.Single(patch => patch.Block?.Id == "table").Block?.Rows;
        Require(partial.Revision == undone.Revision + 1 &&
            changedHead?.Text == "TrX" && changedCells is { Length: 2 } &&
            changedCells.All(row => row.Length == 2) &&
            changedCells[0][0].Text == firstCell[cellEnd..] + "!" &&
            changedCells[0][1].Text == "A2" && changedCells[1][0].Text == "B1" && changedCells[1][1].Text == "B2",
            "Chỉ thay phần văn bản đã chọn, giữ nguyên ô còn lại và cấu trúc bảng.");
        var partialUndo = reopened.History(partial.Revision, redo: false);
        var partialRestored = partialUndo.Patches.Single(patch => patch.Block?.Id == "table").Block?.Rows;
        Require(partialUndo.Patches.Single(patch => patch.Block?.Id == head.Id).Block?.Content?.Text == "Trước bảng" &&
            partialRestored?[0][0].Text == firstCell + "!" &&
            partialRestored[0][0].Marks.SequenceEqual([new Mark(0, 2, "bold")]),
            "Undo một lần khôi phục văn bản và mark của vùng chọn một phần ô.");
        return
        [
            $"Lưu cạnh emoji qua FFI tại table[0,0] UTF-16 {offset} và mở lại đúng ô.",
            $"Giao dịch xuyên bảng revision {saved.Revision} → {removed.Revision}, undo → {undone.Revision}.",
            $"Gõ đè một phần ô dùng offset đoạn {headStart}, table[0,0] {cellEnd}. Revision {partial.Revision}, undo {partialUndo.Revision}.",
        ];
    }

    private ITextRange Find(string text)
    {
        var range = editor.Document.GetRange(0, 0);
        Require(range.FindText(text, int.MaxValue, FindOptions.None) == text.Length, $"Tìm {text} trong TOM.");
        return range;
    }

    private string ProbeSelection((int Start, int End) positions)
    {
        var selection = editor.Document.Selection;
        selection.SetRange(positions.Start, positions.End);
        return $"WinUI TOM yêu cầu {positions.Start}–{positions.End}, nhận {selection.StartPosition}–{selection.EndPosition}.";
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private void WriteError(Exception error)
    {
        status.Text = error.ToString();
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "rich-edit-prototype-error.txt"), error.ToString());
    }

    private async Task WriteReport(string verification = "")
    {
        var document = editor.Document;
        document.GetText(TextGetOptions.None, out var text);
        using var output = new InMemoryRandomAccessStream();
        document.SaveToStream(TextGetOptions.FormatRtf, output);
        using var reader = new DataReader(output.GetInputStreamAt(0));
        await reader.LoadAsync((uint)output.Size);
        var bytes = new byte[output.Size];
        reader.ReadBytes(bytes);
        var rtf = Encoding.ASCII.GetString(bytes);
        var start = document.Selection.StartPosition;
        var end = document.Selection.EndPosition;
        var rows = rtf.Split(@"\trowd", StringSplitOptions.None).Length - 1;
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "rich-edit-prototype.txt"),
            $"Windows {Environment.OSVersion.Version}\nRows: {rows}\nUTF-16 selection: {start}–{end}\n{DescribeText(text)}\n{verification}\n{rtf}");
        status.Text = $"Rich Edit: {rows} hàng RTF · Vùng chọn UTF-16 {start}–{end}";
    }

    private static string DescribeText(string text) => text.Replace("\r", "\\r").Replace("\a", "\\a");
}
#endif
