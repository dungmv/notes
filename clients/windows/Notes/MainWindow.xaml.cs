using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Notes;

/// <summary>
/// The application window. This hosts a Frame that displays pages. Add your
/// UI and logic to MainPage.xaml / MainPage.xaml.cs instead of here so you
/// can use Page features such as navigation events and the Loaded lifecycle.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly DispatcherQueueTimer resizeSaveTimer;
    private StartupWindowSize lastRestoredSize;
    private StartupWindowSize? pendingWindowSize;

    public MainWindow()
    {
        InitializeComponent();

#if DEBUG
        if (Content is FrameworkElement root && Environment.GetEnvironmentVariable("NOTES_VERIFY_THEME") is { } theme)
        {
            root.RequestedTheme = theme switch
            {
                "light" => ElementTheme.Light,
                "dark" => ElementTheme.Dark,
                _ => ElementTheme.Default,
            };
        }
#endif
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.SetIcon("Assets/AppIcon.ico");
        var size = StartupWindowSize.Load();
        var scale = WindowScale;
        var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest);
        var workArea = display?.WorkArea;
        var width = (int)Math.Clamp(Math.Round(size.Width * scale), 1, Math.Max(1, workArea?.Width ?? int.MaxValue));
        var height = (int)Math.Clamp(Math.Round(size.Height * scale), 1, Math.Max(1, workArea?.Height ?? int.MaxValue));
        AppWindow.Resize(new SizeInt32(width, height));
        lastRestoredSize = GetWindowSizeInDips();
        resizeSaveTimer = DispatcherQueue.CreateTimer();
        resizeSaveTimer.Interval = TimeSpan.FromMilliseconds(400);
        resizeSaveTimer.IsRepeating = false;
        resizeSaveTimer.Tick += (_, _) => SavePendingWindowSize();
        AppWindow.Changed += OnWindowChanged;

        // Navigate the root frame to the main page on startup.
        RootFrame.Navigate(typeof(MainPage));
        AppWindow.Closing += (_, args) =>
        {
            if (RootFrame.Content is MainPage page && !page.TryCloseEditor())
            {
                args.Cancel = true;
                return;
            }
            SavePendingWindowSize();
        };
        Activated += (_, args) =>
        {
            if (RootFrame.Content is MainPage page)
                page.OnWindowActivated(args.WindowActivationState != WindowActivationState.Deactivated);
        };
        Closed += (_, _) =>
        {
            AppWindow.Changed -= OnWindowChanged;
            resizeSaveTimer.Stop();
            SavePendingWindowSize();
            (RootFrame.Content as MainPage)?.CloseSession();
        };
    }

    private void OnWindowChanged(AppWindow window, AppWindowChangedEventArgs args)
    {
        if (!args.DidSizeChange || window.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Restored }) return;
        var size = GetWindowSizeInDips();
        if (!size.IsValid || size == lastRestoredSize) return;
        lastRestoredSize = size;
        pendingWindowSize = size;
        resizeSaveTimer.Stop();
        resizeSaveTimer.Start();
    }

    private void SavePendingWindowSize()
    {
        if (pendingWindowSize is not { } size) return;
        try
        {
            size.Save();
            pendingWindowSize = null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            System.Diagnostics.Debug.WriteLine($"Could not save the Notes window size: {error.Message}");
        }
    }

    private double WindowScale
    {
        get
        {
            var dpi = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
            return dpi == 0 ? 1 : dpi / 96d;
        }
    }

    private StartupWindowSize GetWindowSizeInDips()
    {
        var size = AppWindow.Size;
        var scale = WindowScale;
        return new StartupWindowSize((int)Math.Round(size.Width / scale), (int)Math.Round(size.Height / scale));
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);
}
