using System.Runtime.InteropServices;

namespace Notes;

internal static class NativeRichEditHost
{
    internal static void BalanceMargins(nint window, uint dpi)
    {
        const int scrollWidth = 2; // SM_CXVSCROLL
        const int style = -16; // GWL_STYLE
        const int verticalScroll = 0x00200000;
        const uint setMargins = 0x00D3, getMargins = 0x00D4;
        const nuint bothMargins = 3;
        var inset = GetSystemMetricsForDpi(scrollWidth, dpi) + 1; // Include RichEdit's 1px text inset.

        // Wrapping after the first adjustment can toggle the vertical scrollbar.
        for (var pass = 0; pass < 2; pass++)
        {
            var hasScrollBar = (GetWindowLongW(window, style) & verticalScroll) != 0;
            var margins = inset | ((hasScrollBar ? 1 : inset) << 16);
            if (SendMessageW(window, getMargins, 0, 0) == margins) break;
            SendMessageW(window, setMargins, bothMargins, margins);
        }
    }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    [DllImport("user32.dll")]
    private static extern int GetWindowLongW(nint window, int index);

    [DllImport("user32.dll")]
    private static extern nint SendMessageW(nint window, uint message, nuint parameter, nint value);

    internal static nint CreateVisible(nint parent)
    {
        const uint multiline = 0x0004;
        const uint child = 0x40000000;
        const uint layered = 0x00080000;
        const uint visible = 0x10000000;
        const uint tabStop = 0x00010000;
        const uint noHideSelection = 0x0100;
        const uint noOleDragDrop = 0x0008;
        const uint verticalScroll = 0x00200000;
        const uint autoVerticalScroll = 0x0040;
        var window = CreateWindowEx(layered, "RICHEDIT50W", "Native canvas",
            child | multiline | visible | tabStop | noHideSelection | noOleDragDrop | verticalScroll | autoVerticalScroll,
            0, 0, 1, 1, parent, 0, 0, 0);
        if (window == 0)
            throw new InvalidOperationException($"CreateWindowEx failed with {Marshal.GetLastPInvokeError()}.");
        const uint alpha = 0x00000002;
        if (SetLayeredWindowAttributes(window, 0, 255, alpha))
            return window;
        var error = Marshal.GetLastPInvokeError();
        DestroyWindow(window);
        throw new InvalidOperationException($"SetLayeredWindowAttributes failed with {error}.");
    }

    [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateWindowEx(uint extendedStyle, string className, string title, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyWindow(nint window);

    [DllImport("user32.dll")]
    internal static extern nint SetFocus(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height,
        uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetLayeredWindowAttributes(nint window, uint colorKey, byte opacity, uint flags);
}
