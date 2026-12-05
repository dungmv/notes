using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace Notes;

public sealed partial class MainPage : Page
{
    private const double BodyFontSize = 16;
    private const float TitleFontSizeInPoints = 21;
    private const float ParagraphIndentInPoints = 24;

    // Bảng và block nhúng giữ control riêng; paragraph/checklist nằm chung canvas.
    private sealed class View
    {
        internal View(FrameworkElement root, Field[] fields, string kind)
        {
            Root = root;
            Fields = fields;
            Kind = kind;
            SelectionOutline.Margin = root.Margin;
            Surface.Children.Add(root);
            Surface.Children.Add(SelectionOutline);
        }

        internal FrameworkElement Root { get; }
        internal Field[] Fields { get; }
        internal string Kind { get; }
        internal Grid Surface { get; } = new();
        internal Border SelectionOutline { get; } = new()
        {
            BorderThickness = new Thickness(2), IsHitTestVisible = false, Visibility = Visibility.Collapsed,
        };
    }

    private sealed class Field(string id, Cell? cell)
    {
        internal string Id { get; } = id;
        internal Cell? Cell { get; } = cell;
        internal RichEditBox Control { get; set; } = null!;
        internal RichText Content { get; set; } = new("", []);
        internal bool Composing { get; set; }
        internal int CompositionStart { get; set; }
        internal bool Checklist { get; set; }
        internal string? ParagraphStyle { get; set; }
        internal long Started { get; set; }
        internal Canvas? Canvas { get; set; }
        internal CanvasLine? Line { get; set; }
    }

    // Một dòng canvas = một block paragraph/checklist; prefix chỉ dành cho trình bày.
    // Nội dung CRDT bắt đầu sau prefix.
    private sealed class CanvasLine
    {
        internal required string Id { get; init; }
        internal required Field Field { get; init; }
        internal string Kind { get; set; } = "paragraph";
        internal string? Style { get; set; }
        internal int Depth { get; set; }
        internal bool Checked { get; set; }
        internal string PrefixText { get; set; } = "";
        internal int PrefixLen => PrefixText.Length;
        internal bool IsList => Kind == "checklist" || Style is "bullet" or "dashed" or "numbered";
        internal string ListLabel { get; set; } = "";
        internal float ListGutterInPoints => Kind == "checklist" ? ChecklistGutterInPoints :
            IsList ? Math.Max(22, ListLabel.Length * 8 + 5) : 0;
        internal int TomStart { get; set; }   // đầu nội dung trong TOM (sau prefix)
        internal int TomEnd { get; set; }
        // Trạng thái định dạng đã áp lần trước để bỏ qua khi không đổi.
        internal string AppliedKind { get; set; } = "";
        internal string? AppliedStyle { get; set; }
        internal int AppliedLegacyTitleLength { get; set; } = -1;
        internal int AppliedDepth { get; set; } = -1;
        internal string AppliedPrefix { get; set; } = "";
        internal float AppliedListGutterInPoints { get; set; }
        internal string AppliedText { get; set; } = "";
        internal Mark[] AppliedMarks { get; set; } = [];
    }

    // Canvas = một RichEditBox cho cả chuỗi paragraph/checklist liên tiếp.
    private sealed class Canvas
    {
        internal required RichEditBox Box { get; init; }
        internal required Grid Root { get; init; }
        internal Microsoft.UI.Xaml.Controls.Canvas? ListLayer { get; set; }
        internal Dictionary<CanvasLine, ListRow> ListMarkers { get; } = [];
        internal bool ListLayoutQueued { get; set; }
        internal List<CanvasLine> Lines { get; } = [];
        internal string Tom { get; set; } = "";
        internal bool Composing { get; set; }
        internal int CompositionStart { get; set; }
    }

    private readonly Dictionary<string, View> views = [];
    private readonly List<Canvas> canvasList = [];
    private readonly Dictionary<string, Canvas> canvasOf = [];
    private readonly Dictionary<string, Block> blockData = [];
    private readonly List<string> blockOrder = [];
    private readonly Queue<(Field Field, int Offset)> deferred = [];
    private readonly List<double> typing = [];
    private readonly List<double> patches = [];
    private PrototypeEditor? editor;
    private Field? active;
    private ulong revision;
    private bool projecting;

    public MainPage()
    {
        InitializeComponent();
        // Segoe MDL2 Assets on Windows 10 does not contain U+EE4F.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            TableToolbarIcon.Glyph = "\uE80A";

        Loaded += (_, _) => InitializeEditor();
        Unloaded += (_, _) => CloseSession();
        EditorSurface.ActualThemeChanged += (_, _) =>
        {
            if (libraryCanvas == 0 || IsComposing) return;
            librarySelection = CurrentLibrarySelection();
            Run(() => TryProjectLibraryCanvas());
        };
        PreviewKeyDown += PageKeys;
        PointerMoved += (_, _) => ResetAutoLock();
        AddHandler(PointerPressedEvent, new PointerEventHandler((_, args) =>
        {
            ResetAutoLock();
            if (!args.GetCurrentPoint(this).Properties.IsRightButtonPressed) ClearNoteSelection();
        }), true);
        Status.Text = "Đang mở ghi chú…";
    }

    private void Reset()
    {
        editor?.Dispose();
        editor = PrototypeEditor.Open();
        ShowSnapshot(editor.Snapshot());
        Report();
    }

    // ---- Dựng bố cục từ blockData/blockOrder ----

    private void ShowSnapshot(EditorSnapshot snapshot)
    {
        ClearNoteSelection();
        ReleaseLibraryCanvas();
        revision = snapshot.Revision;
        projecting = true;
        try
        {
            deferred.Clear();
            active = null;
            typing.Clear();
            patches.Clear();
            views.Clear();
            canvasList.Clear();
            canvasOf.Clear();
            blockData.Clear();
            blockOrder.Clear();
            Blocks.Children.Clear();
            foreach (var block in snapshot.Blocks)
            {
                blockData[block.Id] = block;
                blockOrder.Add(block.Id);
            }
            SyncLayout();
        }
        finally { projecting = false; }
        Report();
    }

    private void SyncLayout(bool redo = false)
    {
        if (TryProjectLibraryCanvas()) return;
        var desired = new List<FrameworkElement>();
        var groups = new List<(Canvas Canvas, List<string> Ids)>();
        (Field Field, int Start, int End, bool HadFocus)? tableSelection = null;
        Canvas? current = null;
        foreach (var id in blockOrder)
        {
            var block = blockData[id];
            if (block.Kind is "paragraph" or "styled" or "checklist")
            {
                if (current is null)
                {
                    current = GetOrCreateCanvas(id);
                    groups.Add((current, []));
                    desired.Add(current.Root);
                }
                groups[^1].Ids.Add(id);
            }
            else
            {
                current = null;
                if (block.Kind == "table") tableSelection = EnsureTable(id, block, redo) ?? tableSelection;
                else EnsureEmbed(id, block);
                desired.Add(views[id].Surface);
            }
        }
        canvasList.RemoveAll(canvas => groups.All(group => group.Canvas != canvas));
        foreach (var (canvas, ids) in groups) AssignLines(canvas, ids);
        canvasOf.Clear();
        foreach (var canvas in canvasList)
            foreach (var line in canvas.Lines)
                canvasOf[line.Id] = canvas;
        foreach (var canvas in canvasList) ReorderChecklistLines(canvas);
        AssembleChildren(desired);
        foreach (var canvas in canvasList) ProjectCanvas(canvas, redo);
        if (tableSelection is { } selection)
        {
            SetActiveField(selection.Field);
            if (selection.HadFocus) RestoreSelection(selection.Field, selection.Start, selection.End);
            else selection.Field.Control.Document.Selection.SetRange(selection.Start, selection.End);
        }
    }

    private void EditorSurfaceSizeChanged(object sender, SizeChangedEventArgs args)
    {
        PlaceLibraryCanvas();
    }

    private Canvas GetOrCreateCanvas(string headId)
    {
        var canvas = canvasList.FirstOrDefault(item =>
            item.Lines.Count > 0 && item.Lines[0].Id == headId);
        if (canvas is null)
        {
            canvas = NewCanvas();
            canvasList.Add(canvas);
        }
        return canvas;
    }

    private void AssignLines(Canvas canvas, List<string> ids)
    {
        var oldLines = canvas.Lines.ToArray();
        canvas.Lines.Clear();
        foreach (var id in ids)
        {
            var line = oldLines.FirstOrDefault(item => item.Id == id);
            if (line is null)
            {
                var field = new Field(id, null) { Control = canvas.Box, Canvas = canvas };
                line = new CanvasLine { Id = id, Field = field };
                field.Line = line;
            }
            var block = blockData[id];
            line.Kind = block.Kind;
            line.Style = block.Style;
            line.Depth = block.Depth;
            line.Checked = block.Checked;
            line.Field.Content = block.Content ?? line.Field.Content;
            line.Field.Checklist = block.Kind == "checklist";
            line.Field.ParagraphStyle = block.Style;
            canvas.Lines.Add(line);
        }
    }

    private void ReorderChecklistLines(Canvas canvas)
    {
        if (prototypeMode)
        {
            // Prototype giữ thứ tự tài liệu để telemetry đối chiếu fixture.
            return;
        }
        List<CanvasLine> desired;
        if (ChecklistSort.IsChecked == true)
        {
            desired = new List<CanvasLine>(canvas.Lines);
            for (var start = 0; start < desired.Count;)
            {
                if (desired[start].Kind != "checklist")
                {
                    start++;
                    continue;
                }
                var end = start + 1;
                while (end < desired.Count && desired[end].Kind == "checklist") end++;
                var sorted = desired.GetRange(start, end - start).OrderBy(line => line.Checked).ToList();
                for (var index = 0; index < sorted.Count; index++) desired[start + index] = sorted[index];
                start = end;
            }
        }
        else
        {
            desired = blockOrder.Where(id => canvasOf.TryGetValue(id, out var owner) && owner == canvas)
                .Select(id => canvas.Lines.First(line => line.Id == id)).ToList();
        }
        if (desired.SequenceEqual(canvas.Lines)) return;
        canvas.Lines.Clear();
        canvas.Lines.AddRange(desired);
        // Ép áp lại định dạng đoạn sau khi đổi thứ tự hiển thị.
        foreach (var line in canvas.Lines) line.AppliedPrefix = "\uFFFF";
    }

    private void AssembleChildren(IReadOnlyList<FrameworkElement> target)
    {
        var same = Blocks.Children.Count == target.Count;
        for (var index = 0; same && index < target.Count; index++)
            same = ReferenceEquals(Blocks.Children[index], target[index]);
        if (same) return;
        var focused = active?.Control;
        var hadFocus = focused is not null && focused.FocusState != FocusState.Unfocused;
        var raw = (0, 0);
        if (hadFocus && focused is not null)
        {
            var selection = focused.Document.Selection;
            raw = (selection.StartPosition, selection.EndPosition);
        }
        Blocks.Children.Clear();
        foreach (var element in target) Blocks.Children.Add(element);
        if (hadFocus && focused is not null)
        {
            focused.Focus(FocusState.Programmatic);
            focused.Document.Selection.SetRange(raw.Item1, raw.Item2);
        }
    }

    private Canvas NewCanvas()
    {
        var box = new RichEditBox
        {
            AcceptsReturn = true,
            FontSize = BodyFontSize,
            MinHeight = 36,
        };
        if (!prototypeMode)
        {
            var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            box.Background = transparent;
            box.BorderThickness = new Thickness(0);
            box.Padding = new Thickness(0, 4, 0, 4);
            box.TextWrapping = TextWrapping.Wrap;
            box.UseSystemFocusVisuals = true;
            box.Resources["TextControlBorderBrushFocused"] = transparent;
            box.Resources["TextControlBorderBrushPointerOver"] = transparent;
            box.Resources["TextControlBackgroundFocused"] = transparent;
            box.Resources["TextControlBackgroundPointerOver"] = transparent;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, "Nội dung ghi chú");
        }
        var root = new Grid();
        root.Children.Add(box);
        var canvas = new Canvas { Box = box, Root = root };
        RegisterNoteSelection(box);
        box.SizeChanged += (_, _) => QueueListLayout(canvas);
        box.Loaded += (_, _) =>
        {
            // RichEditBox initializes its control font when the template loads.
            if (canvasList.Contains(canvas)) ProjectCanvas(canvas, refreshAppearance: true);
        };
        box.GotFocus += (_, _) => SetActiveField(LineAtCaret(canvas));
        box.SelectionChanged += (_, _) =>
        {
            if (!projecting && box.FocusState != FocusState.Unfocused) SetActiveField(LineAtCaret(canvas));
        };
        box.TextChanging += (_, _) =>
        {
            if (projecting) return;
            if (LineAtCaret(canvas) is { Started: 0 } field) field.Started = Stopwatch.GetTimestamp();
        };
        box.TextChanged += (_, _) =>
        {
            if (!projecting && !canvas.Composing) Run(() => SubmitCanvas(canvas));
        };
        box.TextCompositionStarted += (_, _) =>
        {
            canvas.Composing = true;
            canvas.CompositionStart = box.Document.Selection.StartPosition;
            if (LineAtCaret(canvas) is { } field)
            {
                field.Composing = true;
                field.CompositionStart = Math.Clamp(
                    canvas.CompositionStart - (field.Line?.TomStart ?? 0), 0, field.Content.Text.Length);
            }
            Report();
        };
        box.TextCompositionChanged += (_, args) => canvas.CompositionStart = args.StartIndex;
        box.TextCompositionEnded += (_, _) =>
        {
            canvas.Composing = false;
            if (LineAtCaret(canvas) is { } field)
            {
                field.Composing = false;
                field.Started = Stopwatch.GetTimestamp();
            }
            Run(() =>
            {
                SubmitCanvas(canvas);
                Report();
            });
            // Phím kết thúc composition có thể chèn thêm dấu ngắt; đợi RichEditBox
            // xử lý xong phím đó rồi mới chiếu các patch đã xếp hàng.
            if (deferred.Count != 0)
            {
                DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                    () => Run(FlushDeferred));
            }
            if (pendingSyncReload && !IsComposing)
            {
                DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                    () => Run(ReloadCurrentNotePreservingSelection));
            }
        };
        box.Paste += (_, args) => PasteCanvas(canvas, args);
        return canvas;
    }

    private void EnsureEmbed(string id, Block block)
    {
        if (views.ContainsKey(id)) return;
        var embed = CreateEmbed(block);
        embed.Margin = new Thickness(0, 6, 0, 6);
        views.Add(id, new View(embed, [], block.Kind));
    }

    private (Field Field, int Start, int End, bool HadFocus)? EnsureTable(string id, Block block, bool redo)
    {
        Field? previous = null;
        var rows = block.Rows!;
        // Bảng đổi cấu trúc (thêm/xóa hàng-cột) phải dựng lại lưới ô, không
        // chỉ chiếu nội dung vào các ô cũ.
        if (views.TryGetValue(id, out var existing) &&
            (existing.Kind != block.Kind || existing.Fields.Length != rows.Sum(row => row.Length) ||
             existing.Fields[^1].Cell != new Cell(rows.Length - 1, rows[^1].Length - 1)))
        {
            if (existing.Fields.Contains(active)) previous = active;
            views.Remove(id);
        }
        if (!views.TryGetValue(id, out var view))
        {
            const double minCellWidth = 104;
            var grid = (Grid)((DataTemplate)Resources["CanvasTableGridTemplate"]).LoadContent();
            grid.MinWidth = rows[0].Length * minCellWidth;
            var scroll = new ScrollViewer
            {
                Content = grid,
                HorizontalScrollMode = ScrollMode.Enabled,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollMode = ScrollMode.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Margin = new Thickness(0, 8, 0, 8),
            };
            scroll.SizeChanged += (_, args) => grid.Width = Math.Max(grid.MinWidth, args.NewSize.Width);
            var fields = new List<Field>();
            var cellSurfaceStyle = (Style)Resources["CanvasTableCellSurfaceStyle"];
            foreach (var _ in rows[0]) grid.ColumnDefinitions.Add(new ColumnDefinition());
            for (var row = 0; row < rows.Length; row++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                for (var column = 0; column < rows[row].Length; column++)
                {
                    var field = NewCellField(id, new(row, column));
                    var surface = new Border { Style = cellSurfaceStyle, Child = field.Control };
                    Grid.SetRow(surface, row);
                    Grid.SetColumn(surface, column);
                    grid.Children.Add(surface);
                    fields.Add(field);
                }
            }
            view = new View(scroll, [.. fields], block.Kind);
            views.Add(id, view);
        }
        foreach (var field in view.Fields)
        {
            var content = block.Rows![field.Cell!.Row][field.Cell.Column];
            if (field.Content.Text != content.Text || !field.Content.Marks.SequenceEqual(content.Marks))
                Project(field, content, redo && field == active);
        }
        if (previous?.Cell is not { } oldCell) return null;
        var old = previous.Control.Document.Selection;
        var targetRow = Math.Min(oldCell.Row, rows.Length - 1);
        var targetColumn = Math.Min(oldCell.Column, rows[targetRow].Length - 1);
        var target = view.Fields.First(field => field.Cell == new Cell(targetRow, targetColumn));
        return (target, ClampCaret(target.Content.Text, old.StartPosition), ClampCaret(target.Content.Text, old.EndPosition),
            previous.Control.FocusState != FocusState.Unfocused);
    }

    private Field NewCellField(string id, Cell cell)
    {
        var field = new Field(id, cell) { Control = new RichEditBox
        {
            AcceptsReturn = true, Style = (Style)Resources["CanvasTableCellStyle"],
        } };
        var box = field.Control;
        RegisterNoteSelection(box);
        box.IsReadOnly = ReadOnlyNote;
        if (!prototypeMode) box.Paste += (_, args) => Paste(field, args);
        var automationName = prototypeMode ? $"{id} {cell.Row} {cell.Column}"
            : $"Ô hàng {cell.Row + 1}, cột {cell.Column + 1}";
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, automationName);
        box.GotFocus += (_, _) => SetActiveField(field);
        box.TextChanging += (_, _) =>
        {
            if (!projecting && field.Started == 0) field.Started = Stopwatch.GetTimestamp();
        };
        box.TextChanged += (_, _) =>
        {
            if (!projecting && !field.Composing) Run(() => SubmitText(field));
        };
        box.TextCompositionStarted += (_, _) =>
        {
            field.Composing = true;
            field.CompositionStart = box.Document.Selection.StartPosition;
            Report();
        };
        box.TextCompositionChanged += (_, args) => field.CompositionStart = args.StartIndex;
        box.TextCompositionEnded += (_, _) =>
        {
            field.Composing = false;
            field.Started = Stopwatch.GetTimestamp();
            Run(() =>
            {
                SubmitText(field);
                Report();
            });
            // Phím kết thúc composition có thể chèn thêm dấu ngắt; đợi RichEditBox
            // xử lý xong phím đó rồi mới chiếu các patch đã xếp hàng.
            if (deferred.Count != 0)
            {
                DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                    () => Run(FlushDeferred));
            }
            if (pendingSyncReload && !IsComposing)
            {
                DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                    () => Run(ReloadCurrentNotePreservingSelection));
            }
        };
        return field;
    }

    private Field? LineAtCaret(Canvas canvas) => FieldAt(canvas, canvas.Box.Document.Selection.StartPosition);

    private static Field? FieldAt(Canvas canvas, int offset)
    {
        foreach (var line in canvas.Lines)
        {
            if (offset >= line.TomStart - line.PrefixLen && offset <= line.TomEnd) return line.Field;
        }
        return canvas.Lines.Count > 0 ? canvas.Lines[^1].Field : null;
    }

    // ---- Ánh xạ TOM ↔ nội dung block ----

    private string BuildTom(Canvas canvas)
    {
        var sb = new StringBuilder();
        var numbered = 0;
        for (var index = 0; index < canvas.Lines.Count; index++)
        {
            var line = canvas.Lines[index];
            numbered = line.Kind != "checklist" && line.Style == "numbered" ? numbered + 1 : 0;
            line.ListLabel = line.Style switch
            {
                "bullet" => "•",
                "dashed" => "–",
                "numbered" => $"{numbered}.",
                _ => "",
            };
            line.PrefixText = line.Style == "quote" ? "❝ " : "";
            if (index > 0) sb.Append('\r');
            sb.Append(line.PrefixText);
            line.TomStart = sb.Length;
            sb.Append(line.Field.Content.Text.Replace('\n', '\v'));
            line.TomEnd = sb.Length;
        }
        return sb.ToString();
    }

    // Đọc nội dung block từ một đoạn TOM: bỏ prefix hiện có và đổi ngắt
    // dòng mềm '\v' về '\n'. Prefix bị móp một phần được hấp thụ.
    private static string LineContent(CanvasLine line, string paragraph)
    {
        var prefix = line.PrefixText;
        var length = 0;
        while (length < prefix.Length && length < paragraph.Length && paragraph[length] == prefix[length]) length++;
        return paragraph[length..].Replace('\v', '\n');
    }

    private static string TomToContent(string paragraph) => paragraph.Replace('\v', '\n');

    private static string ReadTom(RichEditBox box)
    {
        box.Document.GetText(TextGetOptions.None, out var text);
        // TOM kết thúc bằng một paragraph ẩn.
        return text.EndsWith('\r') ? text[..^1] : text;
    }

    private string ReadLineText(Canvas canvas, CanvasLine line)
    {
        var index = canvas.Lines.IndexOf(line);
        var paragraphs = ReadTom(canvas.Box).Split('\r');
        return index >= 0 && index < paragraphs.Length ? LineContent(line, paragraphs[index]) : "";
    }

    private string ReadText(Field field)
    {
        if (field.Line is { } line && field.Canvas is { } canvas) return ReadLineText(canvas, line);
        field.Control.Document.GetText(TextGetOptions.None, out var current);
        return (current.EndsWith('\r') ? current[..^1] : current).Replace('\r', '\n');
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

    // ---- Gửi thao tác từ canvas về core ----

    private void SubmitCanvas(Canvas canvas)
    {
        var current = ReadTom(canvas.Box);
        if (SubmitNoteReplacement(canvas.Box, current)) return;
        if (current == canvas.Tom) return;
        if (editor is null && offline is null) return;
        if (ReadOnlyNote)
        {
            ProjectCanvas(canvas);
            return;
        }
        var touched = canvas.Lines.Select(line => line.Field).Where(field => field.Started != 0).ToArray();
        var ops = CanvasOps(canvas, current, out var trigger);
        if (ops.Length == 0)
        {
            // Chỉ hư prefix cục bộ: chiếu lại để khôi phục, không sinh thao tác.
            ProjectCanvas(canvas);
            return;
        }
        ApplyBatch(ops);
        foreach (var field in touched)
        {
            var elapsed = Stopwatch.GetElapsedTime(field.Started);
            field.Started = 0;
#if DEBUG
            if (!prototypeMode) acceptanceProjections?.Add(elapsed.TotalMilliseconds);
#endif
            if (prototypeMode) typing.Add(elapsed.TotalMilliseconds);
        }
        if (trigger is not null) SuggestAfterTrigger(trigger.Value.Field, trigger.Value.End);
        Report();
    }

    private object[] CanvasOps(Canvas canvas, string current, out (Field Field, int End)? trigger)
    {
        trigger = null;
        var lines = canvas.Lines;
        var oldParas = canvas.Tom.Split('\r');
        var newParas = current.Split('\r');
        if (oldParas.Length != lines.Count) return [];
        var ops = new List<object>();
        var start = 0;
        while (start < oldParas.Length && start < newParas.Length && oldParas[start] == newParas[start]) start++;
        var oldEnd = oldParas.Length;
        var newEnd = newParas.Length;
        while (oldEnd > start && newEnd > start && oldParas[oldEnd - 1] == newParas[newEnd - 1]) { oldEnd--; newEnd--; }
        var oldCount = oldEnd - start;
        var newCount = newEnd - start;

        if (oldCount == newCount)
        {
            for (var index = 0; index < oldCount; index++)
                EmitLineReplace(ops, lines[start + index], newParas[start + index], ref trigger);
            return [.. ops];
        }

        if (newCount < oldCount)
        {
            // Xóa dấu đoạn: gộp chuỗi từ cuối vùng lên trước, rồi sửa nội dung
            // từng dòng sống sót theo nội dung TOM hiện tại.
            for (var index = oldEnd - 1; index >= newEnd; index--)
                ops.Add(new { type = "merge_previous", id = lines[index].Id });
            var merged = new string[newCount];
            for (var index = 0; index < newCount - 1; index++) merged[index] = lines[start + index].Field.Content.Text;
            var tail = new StringBuilder();
            for (var index = newCount - 1; index < oldCount; index++) tail.Append(lines[start + index].Field.Content.Text);
            merged[newCount - 1] = tail.ToString();
            for (var index = 0; index < newCount; index++)
            {
                var line = lines[start + index];
                EmitTextOp(ops, line.Id, merged[index], LineContent(line, newParas[start + index]));
            }
            return [.. ops];
        }

        // Tách đoạn: native Enter đã chèn '\r' trong TOM; chuyển thành split op.
        var extra = newCount - oldCount;
        if (oldCount == 0 && start == 0)
        {
            // Chèn trước dòng đầu: split(offset 0) chuyển nội dung của dòng đầu
            // sang khối mới; các khối mới rỗng chen giữa nhận đoạn mới chèn,
            // dòng đầu trở thành đoạn đầu tiên.
            var head = lines[start];
            var content = head.Field.Content.Text;
            var newIds = Enumerable.Range(0, extra).Select(_ => Guid.NewGuid().ToString("N")).ToArray();
            for (var index = extra - 1; index >= 0; index--) ops.Add(SplitFrom(head, 0, newIds[index]));
            EmitTextOp(ops, head.Id, "", LineContent(head, newParas[start]));
            for (var index = 1; index < extra; index++)
                EmitTextOp(ops, newIds[index - 1], "", TomToContent(newParas[start + index]));
            // Khối cuối giữ nguyên nội dung cũ của dòng đầu (đoạn suffix khớp).
            return [.. ops];
        }
        if (oldCount == 0)
        {
            // Chèn sau dòng cuối của phần prefix khớp: split tại cuối dòng trước,
            // rồi split chuỗi trên các khối mới rỗng.
            var previous = lines[start - 1];
            var newIds = Enumerable.Range(0, extra).Select(_ => Guid.NewGuid().ToString("N")).ToArray();
            ops.Add(SplitFrom(previous, previous.Field.Content.Text.Length, newIds[0]));
            for (var index = 1; index < extra; index++)
                ops.Add(SplitFromId(newIds[index - 1], 0, newIds[index], previous));
            for (var index = 0; index < extra; index++)
                EmitTextOp(ops, newIds[index], "", TomToContent(newParas[start + index]));
            return [.. ops];
        }
        var last = lines[oldEnd - 1];
        var simLast = last.Field.Content.Text;
        var firstExtra = TomToContent(newParas[start + oldCount]);
        var boundary = CommonPrefixLen(simLast, firstExtra);
        var ids = Enumerable.Range(0, extra).Select(_ => Guid.NewGuid().ToString("N")).ToArray();
        ops.Add(SplitFromId(last.Id, boundary, ids[0], last));
        // Split ở offset 0 đẩy toàn bộ nội dung xuống khối mới (split_content
        // trả phần sau end), nên split chuỗi phải đứng ở ĐUÔI nội dung khối
        // nguồn để khối đầu giữ phần đuôi đó.
        var carried = simLast.Length - boundary;
        for (var index = 1; index < extra; index++)
        {
            ops.Add(SplitFromId(ids[index - 1], carried, ids[index], last));
            carried = 0;
        }
        for (var index = 0; index < oldCount; index++)
        {
            var line = lines[start + index];
            var sim = index == oldCount - 1 ? simLast[..boundary] : line.Field.Content.Text;
            EmitTextOp(ops, line.Id, sim, LineContent(line, newParas[start + index]));
        }
        EmitTextOp(ops, ids[0], simLast[boundary..], firstExtra);
        for (var index = 1; index < extra; index++)
            EmitTextOp(ops, ids[index], "", TomToContent(newParas[start + oldCount + index]));
        return [.. ops];
    }

    // Split xuất phát từ một dòng canvas; khối mới kế thừa kiểu (checklist
    // tiếp checklist, bullet/numbered/quote/mono tiếp nguyên, title/heading
    // về body theo core).
    private static object SplitFrom(CanvasLine source, int offset, string newId) =>
        SplitFromId(source.Id, offset, newId, source);

    private static object SplitFromId(string sourceId, int offset, string newId, CanvasLine exemplar) =>
        exemplar.Kind == "checklist"
            ? new { type = "split_checklist", id = sourceId, offset, new_id = newId }
            : new { type = "split_paragraph", id = sourceId, offset, new_id = newId };

    private void EmitLineReplace(List<object> ops, CanvasLine line, string paragraph,
        ref (Field Field, int End)? trigger)
    {
        var text = LineContent(line, paragraph);
        var before = line.Field.Content.Text;
        if (text == before) return;
        if (!prototypeMode && text == "[] " && line.Kind != "checklist")
        {
            ops.Add(Replace(line.Field, 0, before.Length, ""));
            ops.Add(new { type = "paragraph_style", id = line.Id, style = (string?)null, checklist = true });
            return;
        }
        var change = Difference(before, text);
        ops.Add(Replace(line.Field, change.Start, change.End, change.Text));
        if (change.Text.EndsWith('>')) trigger = (line.Field, change.Start + change.Text.Length);
    }

    private static void EmitTextOp(List<object> ops, string id, string sim, string target)
    {
        if (sim == target) return;
        var change = Difference(sim, target);
        if (change.Start == change.End && change.Text.Length == 0) return;
        ops.Add(new { type = "replace", id, cell = (object?)null, start = change.Start, end = change.End,
            text = change.Text });
    }

    private static int CommonPrefixLen(string left, string right)
    {
        var length = 0;
        while (length < left.Length && length < right.Length && left[length] == right[length]) length++;
        if (length > 0 && length < left.Length && char.IsLowSurrogate(left[length])) length--;
        return length;
    }

    // ---- Chiếu core ra canvas ----

    private void ProjectCanvas(Canvas canvas, bool advanceCaret = false, bool refreshAppearance = false)
    {
        var previous = projecting;
        projecting = true;
        try
        {
            var expected = BuildTom(canvas);
            var box = canvas.Box;
            var readOnly = box.IsReadOnly;
            // RichEditBox chặn ghi document khi đang read-only.
            if (readOnly) box.IsReadOnly = false;
            try
            {
                var doc = box.Document;
                var selection = doc.Selection;
                var anchor = selection.StartPosition;
                var end = selection.EndPosition;
                var current = ReadTom(box);
                var changeStart = 0;
                var changeEnd = 0;
                if (current != expected)
                {
                    var change = Difference(current, expected);
                    doc.GetRange(change.Start, change.End).SetText(TextSetOptions.None, change.Text);
                    changeStart = change.Start;
                    changeEnd = change.Start + change.Text.Length;
                    // Caret đi theo prefix mới hoặc điểm chèn khi redo.
                    var followInsertion = (advanceCaret || PrefixFollowsCaret(canvas, change)) &&
                        anchor == end && anchor == change.Start && change.Start == change.End;
                    int Translate(int offset) => followInsertion ? offset + change.Text.Length :
                        offset <= change.Start ? offset :
                        offset >= change.End ? offset + change.Text.Length - (change.End - change.Start) :
                        change.Start + change.Text.Length;
                    anchor = Translate(anchor);
                    end = Translate(end);
                }
                foreach (var line in canvas.Lines)
                {
                    var overlaps = changeStart < changeEnd && line.TomStart - line.PrefixLen < changeEnd && changeStart <= line.TomEnd;
                    var legacyTitleLength = 0;
                    if (!prototypeMode && line.Kind == "paragraph" && line.Id == blockOrder[0])
                    {
                        var text = line.Field.Content.Text.AsSpan();
                        var newline = text.IndexOf('\n');
                        legacyTitleLength = newline < 0 ? text.Length : newline;
                    }
                    var dirty = refreshAppearance || overlaps || line.AppliedKind != line.Kind || line.AppliedStyle != line.Style ||
                        line.AppliedLegacyTitleLength != legacyTitleLength ||
                        line.AppliedDepth != line.Depth ||
                        line.AppliedPrefix != line.PrefixText || line.AppliedListGutterInPoints != line.ListGutterInPoints ||
                        line.AppliedText != line.Field.Content.Text ||
                        !line.AppliedMarks.SequenceEqual(line.Field.Content.Marks);
                    if (!dirty) continue;
                    ApplyLineAppearance(box, line, legacyTitleLength);
                    line.AppliedKind = line.Kind;
                    line.AppliedStyle = line.Style;
                    line.AppliedLegacyTitleLength = legacyTitleLength;
                    line.AppliedDepth = line.Depth;
                    line.AppliedPrefix = line.PrefixText;
                    line.AppliedListGutterInPoints = line.ListGutterInPoints;
                    line.AppliedText = line.Field.Content.Text;
                    line.AppliedMarks = line.Field.Content.Marks;
                }
                anchor = Math.Clamp(anchor, 0, expected.Length);
                end = Math.Clamp(end, 0, expected.Length);
                if (selection.StartPosition != anchor || selection.EndPosition != end)
                    selection.SetRange(anchor, end);
            }
            finally
            {
                if (readOnly) box.IsReadOnly = true;
            }
            canvas.Tom = expected;
            SyncListMarkers(canvas);
        }
        finally { projecting = previous; }
    }

    // Text chèn tại caret là prefix của dòng chứa nó.
    private static bool PrefixFollowsCaret(Canvas canvas, (int Start, int End, string Text) change)
    {
        if (change.Start != change.End || change.Text.Length == 0) return false;
        foreach (var line in canvas.Lines)
        {
            if (line.TomStart - line.PrefixLen == change.Start && change.Text == line.PrefixText) return true;
        }
        return false;
    }

    private void ApplyLineAppearance(RichEditBox box, CanvasLine line, int legacyTitleLength)
    {
        // The paragraph terminator carries the style even when the line is empty.
        var range = box.Document.GetRange(line.TomStart - line.PrefixLen, line.TomEnd + 1);
        var format = range.CharacterFormat.GetClone();
        format.Name = line.Style == "monospaced" ? "Consolas" : "Segoe UI";
        format.Bold = line.Style is "title" or "heading" or "subheading" ? FormatEffect.On : FormatEffect.Off;
        format.Italic = FormatEffect.Off;
        format.Underline = UnderlineType.None;
        format.Strikethrough = FormatEffect.Off;
        format.Size = line.Style switch
        {
            "title" => TitleFontSizeInPoints,
            "heading" => 16,
            "subheading" => 14,
            _ => (float)BodyFontSize * .75f,
        };
        range.CharacterFormat = format;
        if (legacyTitleLength > 0)
        {
            var title = box.Document.GetRange(line.TomStart, line.TomStart + legacyTitleLength);
            var appearance = title.CharacterFormat;
            appearance.Size = TitleFontSizeInPoints;
            appearance.Bold = FormatEffect.On;
            title.CharacterFormat = appearance;
        }
        var paragraph = range.ParagraphFormat;
        var indent = ((line.Style == "quote" ? 1 : 0) + line.Depth) * ParagraphIndentInPoints;
        paragraph.ClearAllTabs();
        paragraph.SetIndents(0, indent + line.ListGutterInPoints, 0);
        paragraph.SpaceBefore = 0;
        paragraph.SpaceAfter = line.Style is "title" or "heading" or "subheading" ? 3 : 0;
        range.ParagraphFormat = paragraph;
        foreach (var mark in line.Field.Content.Marks)
        {
            var markedRange = box.Document.GetRange(line.TomStart + mark.Start, line.TomStart + mark.End);
            var marked = markedRange.CharacterFormat;
            if (mark.Style == "bold") marked.Bold = FormatEffect.On;
            if (mark.Style == "italic") marked.Italic = FormatEffect.On;
            if (mark.Style == "underline") marked.Underline = UnderlineType.Single;
            if (mark.Style == "strikethrough") marked.Strikethrough = FormatEffect.On;
            markedRange.CharacterFormat = marked;
        }
        line.Field.ParagraphStyle = line.Style;
        line.Field.Checklist = line.Kind == "checklist";
    }

    // Đường ô bảng: một RichEditBox cho mỗi ô, văn bản '\r' phẳng thành '\n'.
    private void SubmitText(Field field)
    {
        var started = field.Started;
        field.Started = 0;
        if (noteSelectionOwner == field.Control && SubmitNoteReplacement(field.Control, ReadTom(field.Control))) return;
        var current = ReadText(field);
        var old = field.Content.Text;
        if (current == old || (editor is null && offline is null) || ReadOnlyNote) return;
        var change = Difference(old, current);
        Apply(Replace(field, change.Start, change.End, change.Text));
#if DEBUG
        if (started != 0 && !prototypeMode) acceptanceProjections?.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
#endif
        if (prototypeMode && started != 0) typing.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        Report();
    }

    private void Project(Field field, RichText content, bool advanceCaret)
    {
        // RichEditBox chặn ghi document khi đang read-only.
        var readOnly = field.Control.IsReadOnly;
        if (readOnly) field.Control.IsReadOnly = false;
        try
        {
            var doc = field.Control.Document;
            var before = ReadText(field);
            var selection = doc.Selection;
            var anchor = selection.StartPosition;
            var end = selection.EndPosition;
            if (before != content.Text)
            {
                var change = Difference(before, content.Text);
                doc.GetRange(change.Start, change.End).SetText(TextSetOptions.None, change.Text.Replace('\n', '\r'));
                // Caret thu gọn đi theo văn bản được redo khôi phục tại điểm chèn.
                var followInsertion = advanceCaret && anchor == end && anchor == change.Start && change.Start == change.End;
                int Translate(int offset) => followInsertion ? offset + change.Text.Length :
                    offset <= change.Start ? offset :
                    offset >= change.End ? offset + change.Text.Length - (change.End - change.Start) :
                    change.Start + change.Text.Length;
                anchor = Translate(anchor);
                end = Translate(end);
            }
            var format = doc.GetRange(0, content.Text.Length).CharacterFormat;
            format.Bold = FormatEffect.Off;
            format.Italic = FormatEffect.Off;
            format.Underline = UnderlineType.None;
            format.Strikethrough = FormatEffect.Off;
            foreach (var mark in content.Marks)
            {
                var marked = doc.GetRange(mark.Start, mark.End).CharacterFormat;
                if (mark.Style == "bold") marked.Bold = FormatEffect.On;
                if (mark.Style == "italic") marked.Italic = FormatEffect.On;
                if (mark.Style == "underline") marked.Underline = UnderlineType.Single;
                if (mark.Style == "strikethrough") marked.Strikethrough = FormatEffect.On;
            }
            selection.SetRange(Math.Clamp(anchor, 0, content.Text.Length), Math.Clamp(end, 0, content.Text.Length));
            field.Content = content;
        }
        finally
        {
            if (readOnly) field.Control.IsReadOnly = true;
        }
    }

    private void Project(EditorUpdate update, bool redo = false)
    {
        if (update.BaseRevision != revision) throw new InvalidOperationException("Patch revision mismatch.");
        ClearNoteSelection();
        var previousBlock = libraryCanvas != 0 && update.Patches is [{ Type: "upsert", Block: { } next }]
            ? blockData.GetValueOrDefault(next.Id) : null;
        var started = Stopwatch.GetTimestamp();
        projecting = true;
        try
        {
            foreach (var patch in update.Patches)
            {
                if (patch.Type == "delete")
                {
                    blockData.Remove(patch.Id!);
                    blockOrder.Remove(patch.Id!);
                    if (views.TryGetValue(patch.Id!, out var view))
                    {
                        if (view.Fields.Contains(active)) active = null;
                        views.Remove(patch.Id!);
                    }
                }
                else
                {
                    var block = patch.Block!;
                    blockData[block.Id] = block;
                    if (!blockOrder.Contains(block.Id))
                        blockOrder.Insert(Math.Min(patch.Index, blockOrder.Count), block.Id);
                }
            }
            if (previousBlock is null || !TryPatchLibraryText(previousBlock, blockData[previousBlock.Id]))
                SyncLayout(redo);
            revision = update.Revision;
        }
        finally { projecting = false; }
        if (update.Patches.Length > 0)
        {
            if (prototypeMode) patches.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            else
            {
                // Use the previous sort time until the user leaves this note.
                if (noteOrderBeforeEditing is null && NoteList.SelectedItem is NoteRow row && row.Note.Id == currentNote?.Id)
                    noteOrderBeforeEditing = (row.Note.Id, row.Note.Pinned, row.Note.UpdatedAt);
                refreshTimer?.Start();
            }
        }
        Report();
    }

    private static object Replace(Field field, int start, int end, string text) =>
        new { type = "replace", id = field.Id, cell = field.Cell, start, end, text };

    private void Apply(object operation, bool external = false)
    {
        ApplyBatch([operation], external);
    }

    private void ApplyBatch(object[] operations, bool external = false)
    {
#if DEBUG
        if (Environment.GetEnvironmentVariable("NOTES_OPLOG") is "1")
        {
            try
            {
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "oplog.txt"),
                    $"{DateTime.Now:HH:mm:ss.fff} rev={revision} ext={external} ops={JsonSerializer.Serialize(operations)}\n");
            }
            catch { }
        }
#endif
        var expected = revision;
        if (editor is not null) Project(editor.Apply(expected, operations, external));
        else if (offline is not null) Commit(() => offline.Apply(expected, operations, external));
    }

    private void ApplyExternal(Field field, int offset)
    {
        var text = field.Content.Text;
        offset = ClampCaret(text, Math.Max(offset, 0));
        Apply(Replace(field, offset, offset, "✓ "), external: true);
    }

    private void FlushDeferred()
    {
        while (deferred.TryPeek(out var target) && !target.Field.Composing)
        {
            deferred.Dequeue();
            ApplyExternal(target.Field, target.Offset);
        }
    }

    private void SendPatch(VirtualKey key)
    {
        var fields = canvasList.SelectMany(canvas => canvas.Lines, (canvas, line) => line.Field)
            .Concat(views.Values.SelectMany(view => view.Fields));
        var target = key switch
        {
            VirtualKey.F7 => active,
            VirtualKey.F8 when active?.Cell is { } cell =>
                views[active.Id].Fields.FirstOrDefault(field => field.Cell?.Row == cell.Row && field.Cell != cell),
            VirtualKey.F8 => null,
            _ => fields.FirstOrDefault(field => field.Id != active?.Id),
        };
        if (target is null) return;
        if (target.Composing)
        {
            deferred.Enqueue((target, target.CompositionStart));
            Report("Patch queued until IME ends.");
        }
        else ApplyExternal(target, 0);
    }

    private void UndoClick(object sender, RoutedEventArgs args) => Run(() => History(false));
    private void RedoClick(object sender, RoutedEventArgs args) => Run(() => History(true));
    private void PatchOtherClick(object sender, RoutedEventArgs args) => Run(() => SendPatch(VirtualKey.F6));
    private void PatchActiveClick(object sender, RoutedEventArgs args) => Run(() => SendPatch(VirtualKey.F7));
    private void ReplayClick(object sender, RoutedEventArgs args) => Run(Replay);

    private void Replay()
    {
        if (canvasList.Any(canvas => canvas.Composing) ||
            views.Values.SelectMany(view => view.Fields).Any(field => field.Composing)) return;
        Reset();
        var operations = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "M0", "operations-v1.json"));
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "M0", "expected-v1.json"));
        using var sequence = JsonDocument.Parse(operations);
        foreach (var operation in sequence.RootElement.EnumerateArray())
            Project(editor!.ApplyJson($$"""{"revision":{{revision}},"operations":[{{operation.GetRawText()}}]}"""));
        using var snapshot = JsonDocument.Parse(editor!.SnapshotJson());
        using var expectedSnapshot = JsonDocument.Parse(expected);
        var projected = canvasList.All(canvas => canvas.Lines.All(line => ReadLineText(canvas, line) == line.Field.Content.Text))
            && views.Values.SelectMany(view => view.Fields).All(field => ReadText(field) == field.Content.Text);
        Report(projected && JsonElement.DeepEquals(snapshot.RootElement, expectedSnapshot.RootElement)
            ? "Fixture replay PASS." : "Fixture replay FAIL.");
    }

    // Chạy fixture replay tự động cho --m0-verify: kết quả ghi JSON rồi thoát.
    private async Task VerifyM0Replay()
    {
        Replay();
        var pass = Status.Text.Contains("Fixture replay PASS", StringComparison.Ordinal);
        // Bằng chứng chiếu đúng: nội dung core khớp văn bản đọc lại trên UI.
        var lines = canvasList.Select(canvas => new
        {
            lines = canvas.Lines.Select(line => new
            {
                id = line.Id,
                ok = ReadLineText(canvas, line) == line.Field.Content.Text,
            }).ToArray(),
        }).ToArray();
        var cells = views.Values.SelectMany(view => view.Fields)
            .Select(field => new { id = field.Id, ok = ReadText(field) == field.Content.Text }).ToArray();
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "m0-replay-result.json"),
            JsonSerializer.Serialize(new { pass, status = Status.Text, lines, cells },
                new JsonSerializerOptions { WriteIndented = true }));
        Application.Current.Exit();
    }

    private void History(bool redo)
    {
        if (IsComposing || ReadOnlyNote) return;
        if (TryLibraryHistory(redo)) return;
        var expected = revision;
        if (editor is not null) Project(editor.History(expected, redo), redo);
        else if (offline is not null && currentNote is not null)
            Commit(() => offline.History(expected, redo), redo);
    }

    private void PageKeys(object sender, KeyRoutedEventArgs args)
    {
        var key = args.Key;
        ResetAutoLock();
        if (HandleNoteSelectionKeys(args)) return;
#if DEBUG
        var allowPatchKeys = prototypeMode || Environment.GetCommandLineArgs().Contains("--verify-ime-patches");
#else
        var allowPatchKeys = prototypeMode;
#endif
        if (allowPatchKeys && !ReadOnlyNote && key is VirtualKey.F6 or VirtualKey.F7 or VirtualKey.F8)
        {
            args.Handled = true;
            Run(() => SendPatch(key));
            return;
        }
        if (!prototypeMode && HandleOfflineKeys(args)) return;
        if (active is not { } field || field.Composing || field.Control.FocusState == FocusState.Unfocused) return;
        if (ReadOnlyNote || pending is not null) return;

        var shift = IsDown(VirtualKey.Shift);
        if (IsDown(VirtualKey.Control) && key is VirtualKey.Z or VirtualKey.Y)
        {
            args.Handled = true;
            Run(() => History(shift || key == VirtualKey.Y));
        }
        else if (field.Checklist && key == VirtualKey.Tab)
        {
            args.Handled = true;
            Run(() => Apply(new { type = "indent", id = field.Id, delta = shift ? -1 : 1 }));
        }
        else if (field.Line is { } line && field.Canvas is { } canvas && key == VirtualKey.Enter && shift)
        {
            // Ngắt dòng mềm: chèn '\n' qua op, chiếu thành '\v' trong TOM.
            args.Handled = true;
            Run(() =>
            {
                var (start, end) = Selection(field);
                Apply(Replace(field, start, end, "\n"));
            });
        }
        else if (field.Line is { IsList: true } && key == VirtualKey.Enter && field.Content.Text.Length == 0)
        {
            args.Handled = true;
            Run(() => Apply(new { type = "paragraph_style", id = field.Id, style = (string?)null, checklist = false }));
        }
        else if (field.Line is { IsList: true } listLine && key == VirtualKey.Enter &&
                 field.Control.Document.Selection.StartPosition == listLine.TomStart &&
                 field.Control.Document.Selection.EndPosition == listLine.TomStart)
        {
            // An empty paragraph inserted at this boundary could also come from splitting the previous item.
            args.Handled = true;
            Run(() =>
            {
                var newId = Guid.NewGuid().ToString("N");
                Apply(SplitFrom(listLine, 0, newId));
                if (FieldFor(newId) is { } next) RestoreSelection(next, 0, 0);
            });
        }
        else if (field.Line is { } backLine && field.Canvas is { } backCanvas &&
                 key is VirtualKey.Back or VirtualKey.Delete &&
                 field.Control.Document.Selection.StartPosition == field.Control.Document.Selection.EndPosition)
        {
            // Gộp block qua core để giữ đúng cấu trúc danh sách và xử lý prefix trình bày.
            // Backspace ở đầu dòng gộp vào dòng trước, Delete ở cuối kéo dòng sau lên.
            var caret = field.Control.Document.Selection.StartPosition;
            var index = backCanvas.Lines.IndexOf(backLine);
            var joining = key == VirtualKey.Back
                ? index > 0 ? backCanvas.Lines[index - 1] : null
                : index + 1 < backCanvas.Lines.Count ? backCanvas.Lines[index + 1] : null;
            var atBoundary = key == VirtualKey.Back
                ? caret == backLine.TomStart || caret == backLine.TomStart - backLine.PrefixLen
                : caret == backLine.TomEnd;
            if (!atBoundary) return;
            if (ChecklistSort.IsChecked == true &&
                (backLine.Kind == "checklist" || joining?.Kind == "checklist"))
            {
                // Thứ tự trình bày khác thứ tự tài liệu nên không gộp khi bật tự sắp.
                args.Handled = true;
            }
            else if (joining is not null)
            {
                args.Handled = true;
                var mergeId = key == VirtualKey.Back ? backLine.Id : joining.Id;
                var anchorLine = key == VirtualKey.Back ? joining : backLine;
                var offset = anchorLine.Field.Content.Text.Length;
                Run(() =>
                {
                    Apply(new { type = "merge_previous", id = mergeId });
                    var merged = backCanvas.Lines.First(item => item.Id == anchorLine.Id);
                    var position = key == VirtualKey.Back
                        ? merged.TomStart + offset
                        : merged.TomStart + Math.Min(offset, merged.Field.Content.Text.Length);
                    backCanvas.Box.Focus(FocusState.Programmatic);
                    backCanvas.Box.Document.Selection.SetRange(position, position);
                });
            }
            else
            {
                // Đầu/cuối canvas không có gì để gộp — chặn để giữ prefix.
                args.Handled = true;
            }
        }
        // Enter còn lại để RichEditBox xử lý gốc: '\r' sinh ra trong TOM được
        // diff engine chuyển thành split đúng block.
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
        if (!prototypeMode)
        {
            Status.Text = message.Length > 0 ? message
                : pending is not null ? "Có thay đổi chưa lưu"
                : IsComposing ? "Đang nhập…"
                : currentNote is null ? "Chọn hoặc tạo ghi chú."
                : currentNote.Deleted ? "Ghi chú đã xóa"
                : "Đã lưu";
            return;
        }
        var composition = canvasList.Any(canvas => canvas.Composing) ? " · IME composing" : "";
        Status.Text = $"Revision {revision}{composition} · {message}\nEdit to projection: {Summary(typing)} · Patch: {Summary(patches)}";
    }

    private void SetActiveField(Field? field)
    {
        if (active == field) return;
        active = field;
        UpdateEditorCommands();
    }

    private static string Summary(List<double> samples)
    {
        if (samples.Count == 0) return "0 samples";
        var sorted = samples.Order().ToArray();
        return $"{sorted.Length} samples, p50 {sorted[(int)Math.Ceiling(sorted.Length * .5) - 1]:F3} ms, "
            + $"p95 {sorted[(int)Math.Ceiling(sorted.Length * .95) - 1]:F3} ms";
    }

    // ---- Trợ giúp dùng chung cho offline và nghiệm thu ----

    private Field TextField(string blockId) =>
        canvasOf.TryGetValue(blockId, out var canvas)
            ? canvas.Lines.First(line => line.Id == blockId).Field
            : views.TryGetValue(blockId, out var view) && view.Fields.Length > 0
                ? view.Fields[0]
                : throw new InvalidOperationException($"Không tìm thấy block {blockId}.");

    private Field? FieldFor(string? blockId, Cell? cell = null)
    {
        if (blockId is null) return null;
        if (cell is not null && views.TryGetValue(blockId, out var cellView))
            return cellView.Fields.FirstOrDefault(field => field.Cell == cell);
        return canvasOf.TryGetValue(blockId, out var canvas)
            ? canvas.Lines.FirstOrDefault(line => line.Id == blockId)?.Field
            : views.TryGetValue(blockId, out var view) ? view.Fields.FirstOrDefault() : null;
    }

    // Kiểm tra chiếu đúng theo canvas: đọc TOM mỗi canvas một lần thay vì
    // từng dòng (O(n²) trên ghi chú dài).
    internal bool CanvasProjectionMatchesCore()
    {
        foreach (var canvas in canvasList)
        {
            var paragraphs = ReadTom(canvas.Box).Split('\r');
            if (paragraphs.Length != canvas.Lines.Count) return false;
            for (var index = 0; index < canvas.Lines.Count; index++)
            {
                if (LineContent(canvas.Lines[index], paragraphs[index]) !=
                    canvas.Lines[index].Field.Content.Text) return false;
            }
        }
        return views.Values.SelectMany(view => view.Fields)
            .All(field => field.Cell is null || ReadText(field) == field.Content.Text);
    }

    private void RestoreSelection(Field field, int start, int end)
    {
        field.Control.Focus(FocusState.Programmatic);
        var text = field.Content.Text;
        var from = ClampCaret(text, start);
        var to = ClampCaret(text, end);
        if (field.Line is { } line)
        {
            from += line.TomStart;
            to += line.TomStart;
        }
        field.Control.Document.Selection.SetRange(from, to);
        SetActiveField(field);
    }
}
