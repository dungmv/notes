using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Notes;

public sealed partial class MainPage
{
    private const int TableCellWidthTwips = 2000;
    private const int TableCellPaddingTwips = 96;

    private sealed record TableHoverTarget(string NoteId, ulong Revision, EditorCommandPoint Point);
    private sealed record TableHit(EditorCommandPoint Point, double Left, double Right, double CenterY, int FirstSegment);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct TableRowMetrics(int TextLeft, int Top, int Bottom);

    private TableHoverTarget? tableHoverTarget;
    private TableHoverTarget? tableMenuTarget;
    private DispatcherQueueTimer? tableHoverExitTimer;
    private bool tableHoverMenuOpen;

    private TableHit? HitTestLibraryTable(int x, int y, double scale, double edgeTolerance = 0)
    {
        var position = GetLibraryPositionAtPoint(libraryCanvas, x, y);
        var index = Array.FindIndex(librarySpans, span => span.Start <= position && position <= span.End + 1);
        if (index < 0 || librarySegments[index] is not { Cell: { } cell } segment ||
            !blockData.TryGetValue(segment.Id, out var block) || block.Rows is not { } rows)
            return null;

        var columns = rows[cell.Row].Length;
        var first = index - cell.Column;
        if (!GetLibraryTableRowMetrics(libraryCanvas, first, columns, out var row)) return null;

        // Rich Edit returns the first text origin, inside the horizontal cell padding.
        var left = row.TextLeft / scale - TableCellPaddingTwips / 15.0;
        var pointer = x / scale;
        if (pointer < left || y < row.Top || y >= row.Bottom) return null;

        for (var column = 0; column < columns; column++)
        {
            var right = left + TableColumnWidth(block, column) / 15.0;
            if (pointer < right || column == columns - 1 && pointer <= right + edgeTolerance)
                return new TableHit(new EditorCommandPoint(segment.Id, new Cell(cell.Row, column)),
                    left, right, (row.Top + row.Bottom) / (2 * scale), first - cell.Row * columns);
            left = right;
        }
        return null;
    }

    private void UpdateTableHover(int x, int y)
    {
        if (tableHoverMenuOpen || tableResize is not null || libraryCanvas == 0 || dialogOpen || libraryMenuOpen || ReadOnlyNote || IsComposing ||
            currentNote is not { } note || EditorSurface.XamlRoot is not { } root)
            return;

        var hit = HitTestLibraryTable(x, y, root.RasterizationScale);
        if (hit is null || GetTableDivider(hit, x / root.RasterizationScale) is not null)
        {
            HideTableHover();
            return;
        }

        tableHoverExitTimer?.Stop();
        tableHoverTarget = new TableHoverTarget(note.Id, revision, hit.Point);
        var maxX = Math.Max(0, EditorSurface.ActualWidth - TableHoverButton.Width - 2);
        var maxY = Math.Max(0, EditorSurface.ActualHeight - TableHoverButton.Height);
        TableHoverPopup.HorizontalOffset = Math.Clamp(hit.Right - TableHoverButton.Width - 2, 0, maxX);
        TableHoverPopup.VerticalOffset = Math.Clamp(hit.CenterY - TableHoverButton.Height / 2, 0, maxY);
        TableHoverPopup.IsOpen = true;
    }

    private void ScheduleTableHoverExit()
    {
        if (tableHoverMenuOpen || !TableHoverPopup.IsOpen) return;
        if (tableHoverExitTimer is null)
        {
            tableHoverExitTimer = DispatcherQueue.CreateTimer();
            tableHoverExitTimer.Interval = TimeSpan.FromMilliseconds(140);
            tableHoverExitTimer.IsRepeating = false;
            tableHoverExitTimer.Tick += (_, _) => HideTableHover();
        }
        tableHoverExitTimer.Start();
    }

    private void HideTableHover()
    {
        tableHoverExitTimer?.Stop();
        if (tableHoverMenuOpen) return;
        tableHoverTarget = null;
        TableHoverPopup.IsOpen = false;
    }

    private void TableHoverButtonEntered(object sender, PointerRoutedEventArgs args) => tableHoverExitTimer?.Stop();

    private void TableHoverButtonExited(object sender, PointerRoutedEventArgs args) => ScheduleTableHoverExit();

    private void TableHoverMenuOpening(object sender, object args)
    {
        tableHoverExitTimer?.Stop();
        tableHoverMenuOpen = true;
        tableMenuTarget = tableHoverTarget;
        foreach (var item in TableHoverMenu.Items.OfType<MenuFlyoutItem>())
            item.IsEnabled = IsCurrentTableTarget(tableMenuTarget) && tableMenuTarget!.Point.Cell is { } cell &&
                blockData.TryGetValue(tableMenuTarget.Point.Id, out var block) && block.Rows is { } rows &&
                CanApplyTableOperation((string)item.Tag, rows, cell);
    }

    private void TableHoverOperationClick(object sender, RoutedEventArgs args)
    {
        if (tableMenuTarget is { } target && IsCurrentTableTarget(target))
            Run(() => ApplyTableOperation((string)((FrameworkElement)sender).Tag, target.Point));
    }

    private void TableHoverMenuClosed(object sender, object args)
    {
        var target = tableMenuTarget;
        tableMenuTarget = null;
        tableHoverMenuOpen = false;
        HideTableHover();
        if (target is not null && target.NoteId == currentNote?.Id && !dialogOpen && !libraryMenuOpen)
            FocusEditor();
    }

    private bool IsCurrentTableTarget(TableHoverTarget? target) =>
        target is not null && target.NoteId == currentNote?.Id && target.Revision == revision &&
        libraryCanvas != 0 && !ReadOnlyNote && !IsComposing && !dialogOpen && !libraryMenuOpen;

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern int GetLibraryPositionAtPoint(nint canvas, int x, int y);

    [DllImport("NotesRichEditProbe.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLibraryTableRowMetrics(nint canvas, int first, int count, out TableRowMetrics metrics);
}
