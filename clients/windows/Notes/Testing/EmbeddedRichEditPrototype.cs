#if DEBUG
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Notes;

internal sealed class EmbeddedRichEditPrototype : Window
{
    private readonly Grid root = new();
    private readonly Border surface = new();
    private readonly TextBlock status = new();
    private nint module;
    private nint editor;
    private nint projection;

    internal EmbeddedRichEditPrototype()
    {
        Title = "Notes · Embedded Rich Edit prototype";
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var focus = new Button { Content = "Focus native canvas" };
        focus.Click += (_, _) => NativeRichEditProbe.SetFocus(editor);
        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Padding = new Thickness(12),
            Spacing = 12,
        };
        toolbar.Children.Add(focus);
        toolbar.Children.Add(new TextBox { Header = "WinUI focus checkpoint", Width = 220 });
        toolbar.Children.Add(status);
        root.Children.Add(toolbar);
        Grid.SetRow(surface, 1);
        root.Children.Add(surface);
        surface.Loaded += (_, _) => Mount();
        surface.SizeChanged += (_, _) => PlaceEditor();
        Closed += (_, _) => ReleaseEditor();
        Content = root;
    }

    private void Mount()
    {
        if (editor != 0)
            return;
        try
        {
            module = NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, "msftedit.dll"));
            var parent = WinRT.Interop.WindowNative.GetWindowHandle(this);
            editor = NativeRichEditProbe.CreateVisible(parent);
            PlaceEditor();
            var path = AppContext.BaseDirectory;
            var png = Convert.ToBase64String(File.ReadAllBytes(Path.Combine(path, "M1", "pixel.png")));
            var fixture = RichEditPrototype.FixtureBytes();
            var store = Path.Combine(path, "embedded-probe-" + Guid.NewGuid().ToString("N"));
            projection = AttachProjection(editor, fixture, fixture.Length, Path.Combine(path, "notes_ffi.dll"),
                store, png, Path.Combine(path, "embedded-probe.txt"));
            if (projection == 0)
                throw new InvalidOperationException("Check embedded-probe.txt for the native failure.");
            status.Text = "Rust embed replay passed";
        }
        catch (Exception error)
        {
            ReleaseEditor();
            status.Text = error.Message;
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "embedded-launch-error.txt"), error.ToString());
        }
    }

    private void PlaceEditor()
    {
        if (editor == 0 || surface.XamlRoot is null)
            return;
        var origin = surface.TransformToVisual(root).TransformPoint(new Point(0, 0));
        var scale = surface.XamlRoot.RasterizationScale;
        const uint noActivate = 0x0010;
        NativeRichEditProbe.SetWindowPos(editor, 0, (int)Math.Round(origin.X * scale), (int)Math.Round(origin.Y * scale),
            (int)Math.Round(surface.ActualWidth * scale), (int)Math.Round(surface.ActualHeight * scale), noActivate);
    }

    private void ReleaseEditor()
    {
        if (projection != 0)
            DetachProjection(projection);
        if (editor != 0)
            NativeRichEditProbe.DestroyWindow(editor);
        if (module != 0)
            NativeLibrary.Free(module);
        projection = editor = module = 0;
    }

    [DllImport("NotesRichEditProbe.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern nint AttachProjection(nint editor, byte[] bytes, int count, string core,
        string directory, string png, string log);

    [DllImport("NotesRichEditProbe.dll", ExactSpelling = true)]
    private static extern void DetachProjection(nint projection);

}
#endif
