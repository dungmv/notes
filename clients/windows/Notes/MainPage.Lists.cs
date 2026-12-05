using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using ListLayer = Microsoft.UI.Xaml.Controls.Canvas;

namespace Notes;

public sealed partial class MainPage
{
    private const float ChecklistGutterInPoints = 19.5f;
    private const double ChecklistTextGap = 10;
    private const double PointsPerDip = .75;

    private sealed record ListRow(Grid Gutter, FrameworkElement Marker);

    private sealed class ListMargin : UserControl
    {
        internal ListMargin()
        {
            Content = new Border { Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.IBeam);
        }
    }

    private sealed class ChecklistMarker : ToggleButton
    {
        internal ChecklistMarker()
        {
            ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Hand);
        }
    }

    private ToggleButton CreateChecklistMarker(CanvasLine line)
    {
        var marker = new ChecklistMarker
        {
            Content = "",
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, ChecklistTextGap, 0),
        };
        void ToggleFromMarker(object sender, RoutedEventArgs args)
        {
            if (projecting || marker.IsChecked == line.Checked) return;
            if (!ReadOnlyNote && !IsComposing) Run(() => ToggleChecklist(line.Field));
            marker.IsChecked = line.Checked;
        }
        marker.Checked += ToggleFromMarker;
        marker.Unchecked += ToggleFromMarker;
        return marker;
    }

    private void SyncListMarkers(Canvas canvas)
    {
        var lines = canvas.Lines.Where(line => line.IsList).ToArray();
        var currentLines = lines.ToHashSet();
        foreach (var (line, row) in canvas.ListMarkers.ToArray())
        {
            if (currentLines.Contains(line) && (row.Marker is ToggleButton) == (line.Kind == "checklist")) continue;
            canvas.ListLayer!.Children.Remove(row.Gutter);
            canvas.ListMarkers.Remove(line);
        }
        if (lines.Length == 0) return;

        if (canvas.ListLayer is null)
        {
            canvas.ListLayer = new ListLayer();
            canvas.Root.Children.Add(canvas.ListLayer);
        }
        foreach (var line in lines)
        {
            if (!canvas.ListMarkers.TryGetValue(line, out var row))
            {
                FrameworkElement marker = line.Kind == "checklist" ? CreateChecklistMarker(line) : new TextBlock
                {
                    FontSize = BodyFontSize,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false,
                };
                if (marker is TextBlock) AutomationProperties.SetAccessibilityView(marker, AccessibilityView.Raw);
                var margin = new ListMargin();
                margin.Tapped += (_, args) =>
                {
                    if (IsComposing) return;
                    args.Handled = true;
                    RestoreSelection(line.Field, 0, 0);
                };
                var gutter = new Grid { Visibility = Visibility.Collapsed };
                gutter.Children.Add(margin);
                gutter.Children.Add(marker);
                row = new ListRow(gutter, marker);
                canvas.ListMarkers.Add(line, row);
                canvas.ListLayer.Children.Add(gutter);
            }
            if (row.Marker is ToggleButton toggle)
            {
                toggle.Style = (Style)Resources[line.Checked ? "CanvasCheckboxCheckedStyle" : "CanvasCheckboxStyle"];
                toggle.IsChecked = line.Checked;
                toggle.IsEnabled = !ReadOnlyNote;
                AutomationProperties.SetName(toggle, string.IsNullOrWhiteSpace(line.Field.Content.Text)
                    ? "Mục checklist"
                    : line.Field.Content.Text);
            }
            else ((TextBlock)row.Marker).Text = line.ListLabel;
        }
        QueueListLayout(canvas);
    }

    private void QueueListLayout(Canvas canvas)
    {
        if (canvas.ListMarkers.Count == 0 || canvas.ListLayoutQueued) return;
        canvas.ListLayoutQueued = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            canvas.ListLayoutQueued = false;
            if (!canvas.Box.IsLoaded) return;
            var document = canvas.Box.Document;
            var padding = canvas.Box.Padding;
            foreach (var (line, row) in canvas.ListMarkers)
            {
                document.GetRange(line.TomStart, line.TomStart).GetRect(PointOptions.ClientCoordinates | PointOptions.AllowOffClient,
                    out var bounds, out _);
                if (bounds.Height <= 0)
                {
                    row.Gutter.Visibility = Visibility.Collapsed;
                    continue;
                }
                var markerLeft = padding.Left + line.Depth * ParagraphIndentInPoints / PointsPerDip;
                row.Gutter.Width = markerLeft + line.ListGutterInPoints / PointsPerDip;
                if (row.Marker is TextBlock label) label.Margin = new Thickness(markerLeft, 0, 0, 0);
                row.Gutter.Height = bounds.Height;
                ListLayer.SetTop(row.Gutter, bounds.Y + padding.Top);
                row.Gutter.Visibility = Visibility.Visible;
            }
        });
    }
}
