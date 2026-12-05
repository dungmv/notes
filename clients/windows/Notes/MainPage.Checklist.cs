using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using ChecklistLayer = Microsoft.UI.Xaml.Controls.Canvas;

namespace Notes;

public sealed partial class MainPage
{
    private const float ChecklistGutterInPoints = 19.5f;
    private const double ChecklistTextGap = 10;

    private sealed record ChecklistRow(Grid Gutter, ToggleButton Marker);

    private sealed class ChecklistMargin : UserControl
    {
        internal ChecklistMargin()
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

    private void SyncChecklistMarkers(Canvas canvas)
    {
        var lines = canvas.Lines.Where(line => line.Kind == "checklist").ToArray();
        foreach (var line in canvas.ChecklistMarkers.Keys.Except(lines).ToArray())
        {
            canvas.ChecklistLayer!.Children.Remove(canvas.ChecklistMarkers[line].Gutter);
            canvas.ChecklistMarkers.Remove(line);
        }
        if (lines.Length == 0) return;

        if (canvas.ChecklistLayer is null)
        {
            canvas.ChecklistLayer = new ChecklistLayer();
            canvas.Root.Children.Add(canvas.ChecklistLayer);
        }
        foreach (var line in lines)
        {
            if (!canvas.ChecklistMarkers.TryGetValue(line, out var row))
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
                    if (!ReadOnlyNote && !IsComposing)
                        Run(() => ToggleChecklist(line.Field));
                    marker.IsChecked = line.Checked;
                }
                marker.Checked += ToggleFromMarker;
                marker.Unchecked += ToggleFromMarker;
                var margin = new ChecklistMargin();
                margin.Tapped += (_, args) =>
                {
                    if (IsComposing) return;
                    args.Handled = true;
                    RestoreSelection(line.Field, 0, 0);
                };
                var gutter = new Grid { Visibility = Visibility.Collapsed };
                gutter.Children.Add(margin);
                gutter.Children.Add(marker);
                row = new ChecklistRow(gutter, marker);
                canvas.ChecklistMarkers.Add(line, row);
                canvas.ChecklistLayer.Children.Add(gutter);
            }
            row.Marker.Style = (Style)Resources[line.Checked ? "CanvasCheckboxCheckedStyle" : "CanvasCheckboxStyle"];
            row.Marker.IsChecked = line.Checked;
            row.Marker.IsEnabled = !ReadOnlyNote;
            AutomationProperties.SetName(row.Marker, string.IsNullOrWhiteSpace(line.Field.Content.Text)
                ? "Mục checklist"
                : line.Field.Content.Text);
        }
        QueueChecklistLayout(canvas);
    }

    private void QueueChecklistLayout(Canvas canvas)
    {
        if (canvas.ChecklistMarkers.Count == 0 || canvas.ChecklistLayoutQueued) return;
        canvas.ChecklistLayoutQueued = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            canvas.ChecklistLayoutQueued = false;
            if (!canvas.Box.IsLoaded) return;
            var document = canvas.Box.Document;
            var padding = canvas.Box.Padding;
            foreach (var (line, row) in canvas.ChecklistMarkers)
            {
                document.GetRange(line.TomStart, line.TomStart).GetRect(PointOptions.ClientCoordinates | PointOptions.AllowOffClient,
                    out var bounds, out _);
                if (bounds.Height <= 0)
                {
                    row.Gutter.Visibility = Visibility.Collapsed;
                    continue;
                }
                row.Gutter.Width = padding.Left + (line.Depth * ParagraphIndentInPoints + ChecklistGutterInPoints) / .75;
                row.Gutter.Height = bounds.Height;
                ChecklistLayer.SetTop(row.Gutter, bounds.Y + padding.Top);
                row.Gutter.Visibility = Visibility.Visible;
            }
        });
    }
}
