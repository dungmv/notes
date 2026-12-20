namespace Notes;

public sealed partial class MainPage
{
    private const double TableDividerTolerance = 4;
    private const int MinimumTableColumnWidth = 600;
    private const int MaximumTableColumnWidth = 30000;

    private sealed record TableResizeDrag(TableHoverTarget Target, int PointerX, double Scale,
        double Edge, int Width, int MaximumWidth);

    private TableResizeDrag? tableResize;

    private static int TableColumnWidth(Block block, int column) =>
        block.ColumnWidthsTwips is { Length: > 0 } widths ? widths[column] : TableCellWidthTwips;

    private static (int Column, double Edge)? GetTableDivider(TableHit hit, double pointer)
    {
        var column = hit.Point.Cell!.Column;
        if (Math.Abs(hit.Right - pointer) <= TableDividerTolerance) return (column, hit.Right);
        if (column > 0 && Math.Abs(hit.Left - pointer) <= TableDividerTolerance) return (column - 1, hit.Left);
        return null;
    }

    private bool HandleTableResize(CanvasCommand command, int x, int y)
    {
        if (command == CanvasCommand.TableResizeCancel)
        {
            CancelTableResize();
            return true;
        }
        if (command is CanvasCommand.TableResizeMove or CanvasCommand.TableResizeEnd)
        {
            if (tableResize is not { } drag) return false;
            var width = Math.Clamp(drag.Width + (int)Math.Round((x - drag.PointerX) * 15.0 / drag.Scale),
                MinimumTableColumnWidth, drag.MaximumWidth);
            if (command == CanvasCommand.TableResizeEnd)
            {
                CancelTableResize();
                if (width != drag.Width && IsCurrentTableTarget(drag.Target))
                {
                    var bookmark = CurrentLibrarySelection();
                    var point = drag.Target.Point;
                    Run(() => CommitLibraryOperations([
                        new WireObject { ["type"] = "table_resize_column", ["id"] = point.Id, ["column"] = point.Cell!.Column, ["width_twips"] = width },
                    ], bookmark, bookmark));
                }
            }
            else UpdateTableResizeGuide(drag, width);
            return true;
        }

        if (tableHoverMenuOpen || libraryCanvas == 0 || dialogOpen || libraryMenuOpen || ReadOnlyNote || IsComposing ||
            currentNote is not { } note || EditorSurface.XamlRoot is not { } root)
            return false;

        var scale = root.RasterizationScale;
        var hit = HitTestLibraryTable(x, y, scale, TableDividerTolerance);
        if (hit is null || GetTableDivider(hit, x / scale) is not { } divider) return false;
        if (command == CanvasCommand.TableResizeHitTest) return true;

        HideTableHover();
        var block = blockData[hit.Point.Id];
        var rows = block.Rows!;
        var columns = rows[0].Length;
        var tableWidth = 0;
        for (var column = 0; column < columns; column++) tableWidth += TableColumnWidth(block, column);
        var left = hit.Left;
        for (var column = 0; column < hit.Point.Cell!.Column; column++) left -= TableColumnWidth(block, column) / 15.0;
        var currentWidth = TableColumnWidth(block, divider.Column);
        var availableTwips = (int)((EditorSurface.ActualWidth - left - 18) * 15);
        var maximumWidth = Math.Min(MaximumTableColumnWidth, currentWidth + Math.Max(0, availableTwips - tableWidth));
        var target = new TableHoverTarget(note.Id, revision,
            new EditorCommandPoint(block.Id, new Cell(hit.Point.Cell.Row, divider.Column)));
        var dragState = new TableResizeDrag(target, x, scale, divider.Edge, currentWidth, maximumWidth);
        tableResize = dragState;
        var top = GetLibraryTableRowMetrics(libraryCanvas, hit.FirstSegment, columns, out var first)
            ? Math.Max(0, first.Top / scale) : 0;
        var bottom = GetLibraryTableRowMetrics(libraryCanvas, hit.FirstSegment + (rows.Length - 1) * columns, columns, out var last)
            ? Math.Min(EditorSurface.ActualHeight, last.Bottom / scale) : EditorSurface.ActualHeight;
        TableResizeGuidePopup.VerticalOffset = top;
        TableResizeGuide.Height = Math.Max(0, bottom - top);
        UpdateTableResizeGuide(dragState, currentWidth);
        return true;
    }

    private void UpdateTableResizeGuide(TableResizeDrag drag, int width)
    {
        TableResizeGuidePopup.HorizontalOffset = drag.Edge + (width - drag.Width) / 15.0 - TableResizeGuide.Width / 2;
        TableResizeGuidePopup.IsOpen = true;
    }

    private void CancelTableResize()
    {
        tableResize = null;
        TableResizeGuidePopup.IsOpen = false;
    }
}
