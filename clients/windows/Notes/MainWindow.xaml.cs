using Microsoft.UI.Xaml;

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

        // Navigate the root frame to the main page on startup.
        RootFrame.Navigate(typeof(MainPage));
        AppWindow.Closing += (_, args) =>
        {
            if (RootFrame.Content is MainPage page && !page.TryCloseEditor())
                args.Cancel = true;
        };
        Activated += (_, args) =>
        {
            if (RootFrame.Content is MainPage page)
                page.OnWindowActivated(args.WindowActivationState != WindowActivationState.Deactivated);
        };
        Closed += (_, _) => (RootFrame.Content as MainPage)?.CloseSession();
    }
}
