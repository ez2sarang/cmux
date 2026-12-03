using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

internal static class ClipboardCopy
{
    private const uint MoveableMemory = 0x0002;
    private const uint UnicodeText = 13;
    private static readonly IntPtr MessageOnlyWindow = new IntPtr(-3);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr handle);
    [DllImport("kernel32.dll")]
    private static extern bool GlobalUnlock(IntPtr handle);
    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalFree(IntPtr handle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(uint exStyle, string className, string title,
        uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu,
        IntPtr instance, IntPtr parameter);
    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr window);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr window);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint format, IntPtr handle);
    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();

    private static int Main()
    {
        try
        {
            Console.InputEncoding = new UTF8Encoding(false, true);
            string selection = Console.In.ReadToEnd();
            if (selection.Length > 0)
                WriteClipboard(Encoding.Unicode.GetBytes(selection + '\0'));
            return 0;
        }
        catch (Exception)
        {
            Console.Error.WriteLine("cmux-copy-windows: could not copy the selection");
            return 1;
        }
    }

    private static void WriteClipboard(byte[] text)
    {
        IntPtr memory = GlobalAlloc(MoveableMemory, (UIntPtr)text.Length);
        if (memory == IntPtr.Zero)
            throw new Win32Exception();

        IntPtr owner = IntPtr.Zero;
        try
        {
            IntPtr buffer = GlobalLock(memory);
            if (buffer == IntPtr.Zero)
                throw new Win32Exception();
            try
            {
                Marshal.Copy(text, 0, buffer, text.Length);
            }
            finally
            {
                GlobalUnlock(memory);
            }

            owner = CreateWindowEx(0, "STATIC", null, 0, 0, 0, 0, 0,
                MessageOnlyWindow, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (owner == IntPtr.Zero)
                throw new Win32Exception();

            for (int attempt = 0; !OpenClipboard(owner); attempt++)
            {
                if (attempt == 5)
                    throw new Win32Exception();
                Thread.Sleep(10);
            }

            try
            {
                if (!EmptyClipboard() || SetClipboardData(UnicodeText, memory) == IntPtr.Zero)
                    throw new Win32Exception();
                // Windows now owns the fully rendered Unicode data.
                memory = IntPtr.Zero;
            }
            finally
            {
                CloseClipboard();
            }
        }
        finally
        {
            if (owner != IntPtr.Zero)
                DestroyWindow(owner);
            if (memory != IntPtr.Zero)
                GlobalFree(memory);
        }
    }
}
