using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Notes;

// Probe the Windows desktop Rich Edit host with the same bytes used by RichEditBox.
internal static class NativeRichEditProbe
{
    private const uint GetOleInterface = 0x0400 + 60;
    private const uint ExGetSelection = 0x0400 + 52;
    private const uint ExSetSelection = 0x0400 + 55;
    private const uint StreamIn = 0x0400 + 73;
    private const uint FindTextExUnicode = 0x0400 + 124;
    private const int SearchDown = 1;
    private const int FormatRtf = 2;
    internal const uint Multiline = 0x0004;
    internal const uint Child = 0x40000000;

    internal static nint CreateVisible(nint parent)
    {
        const uint layered = 0x00080000;
        const uint visible = 0x10000000;
        const uint tabStop = 0x00010000;
        const uint noHideSelection = 0x0100;
        const uint noOleDragDrop = 0x0008;
        const uint verticalScroll = 0x00200000;
        const uint autoVerticalScroll = 0x0040;
        var window = CreateWindowEx(layered, "RICHEDIT50W", "Native canvas",
            Child | Multiline | visible | tabStop | noHideSelection | noOleDragDrop | verticalScroll | autoVerticalScroll,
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

    internal static string[] Run(nint parent, byte[] rtf)
    {
        var path = Path.Combine(Environment.SystemDirectory, "msftedit.dll");
        var module = NativeLibrary.Load(path);
        try
        {
            var window = CreateWindowEx(0, "RICHEDIT50W", "", Child | Multiline, 0, 0, 640, 480, parent, 0, 0, 0);
            if (window == 0) throw new InvalidOperationException($"CreateWindowEx RICHEDIT50W: {Marshal.GetLastPInvokeError()}.");
            try
            {
                Load(window, rtf);
                var before = Find(window, "Trước bảng");
                var cell = Find(window, "A1 Tiếng Việt 😀");
                var after = Find(window, "Sau bảng");
                return
                [
                    $"Win32 msftedit.dll {FileVersionInfo.GetVersionInfo(path).FileVersion}.",
                    CheckTomDocument(window),
                    Select(window, before.Start + 2, cell.Start + 2),
                    Select(window, cell.Start + 2, after.Start + 2),
                    Select(window, cell.Start + 1, cell.Start + 2),
                ];
            }
            finally { DestroyWindow(window); }
        }
        finally { NativeLibrary.Free(module); }
    }

    private static string CheckTomDocument(nint window)
    {
        if (SendOle(window, GetOleInterface, 0, out var ole) == 0 || ole == 0)
            throw new InvalidOperationException("EM_GETOLEINTERFACE did not return a Rich Edit object.");
        try
        {
            var iid = new Guid("C241F5E0-7206-11D8-A2C7-00A0D1D6C6B3");
            var result = Marshal.QueryInterface(ole, in iid, out var document);
            if (document != 0)
                Marshal.Release(document);
            return $"Win32 child of WinUI QueryInterface(ITextDocument2) = 0x{result:X8}.";
        }
        finally { Marshal.Release(ole); }
    }

    private static void Load(nint window, byte[] rtf)
    {
        var offset = 0;
        StreamReader read = (nuint _, nint buffer, int capacity, out int count) =>
        {
            count = Math.Min(capacity, rtf.Length - offset);
            Marshal.Copy(rtf, offset, buffer, count);
            offset += count;
            return 0;
        };
        var stream = new EditStream { Callback = Marshal.GetFunctionPointerForDelegate(read) };
        SendStream(window, StreamIn, FormatRtf, ref stream);
        GC.KeepAlive(read);
        if (stream.Error != 0) throw new InvalidOperationException($"EM_STREAMIN: {stream.Error}.");
    }

    private static CharRange Find(nint window, string text)
    {
        var search = new FindText { Range = new CharRange(0, -1), Text = text };
        if (SendFind(window, FindTextExUnicode, SearchDown, ref search) < 0)
            throw new InvalidOperationException($"Win32 TOM thiếu văn bản: {text}.");
        return search.Match;
    }

    private static string Select(nint window, int start, int end)
    {
        var selection = new CharRange(start, end);
        SendRange(window, ExSetSelection, 0, ref selection);
        SendRange(window, ExGetSelection, 0, ref selection);
        return $"Win32 yêu cầu {start}–{end}, nhận {selection.Start}–{selection.End}.";
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate uint StreamReader(nuint cookie, nint buffer, int capacity, out int count);

    [StructLayout(LayoutKind.Sequential)]
    private struct CharRange(int start, int end)
    {
        public int Start = start;
        public int End = end;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
    private struct FindText
    {
        public CharRange Range;
        [MarshalAs(UnmanagedType.LPWStr)] public string Text;
        public CharRange Match;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct EditStream
    {
        public nuint Cookie;
        public uint Error;
        public nint Callback;
    }

    [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern nint CreateWindowEx(uint extendedStyle, string className, string title, uint style,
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

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendOle(nint window, uint message, nint parameter, out nint ole);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendStream(nint window, uint message, nint format, ref EditStream stream);

    [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
    private static extern nint SendFind(nint window, uint message, nint flags, ref FindText search);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendRange(nint window, uint message, nint parameter, ref CharRange range);
}
