using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Notes;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    internal static Window? MainWindow;

    private Window? _window;
    private QuickNoteWindow? _quickNote;

    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        InitializeComponent();
    }

    internal static string GetDataDirectory()
    {
        var args = Environment.GetCommandLineArgs();
        var index = Array.IndexOf(args, "--data-dir");
        if (index == args.Length - 1) throw new ArgumentException("--data-dir cần đường dẫn.");
        var root = (index >= 0 ? args[index + 1] : Environment.GetEnvironmentVariable("NOTES_DATA_DIR"))
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Notes");
        return Path.GetFullPath(root);
    }

    /// <summary>
    /// Invoked when the application is launched.
    /// </summary>
    /// <param name="args">Details about the launch request and process.</param>
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
#if DEBUG
        if (Environment.GetCommandLineArgs().Contains("--embedded-rich-edit-prototype"))
        {
            _window = new EmbeddedRichEditPrototype();
            _window.Activate();
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--rich-edit-prototype"))
        {
            _window = new RichEditPrototype();
            _window.Activate();
            return;
        }
#endif
        _window = new MainWindow();
        MainWindow = _window;
        _window.Activate();
        // Win+Alt+N mở Quick Note; chỉ khả dụng sau khi kho dữ liệu đã mở.
        HotKeyMonitor.Start(() => _window?.DispatcherQueue.TryEnqueue(() =>
        {
            var root = MainPage.DataRootStatic;
            if (root is null || _quickNote is not null) return;
            _quickNote = new QuickNoteWindow(root);
            _quickNote.Closed += (_, _) => _quickNote = null;
            _quickNote.Activate();
        }));
    }
}
