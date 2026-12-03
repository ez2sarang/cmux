using System;
using System.Text;
using System.Windows.Forms;

internal static class ClipboardCopy
{
    [STAThread]
    private static int Main()
    {
        try
        {
            Console.InputEncoding = new UTF8Encoding(false, true);
            string selection = Console.In.ReadToEnd();
            if (selection.Length == 0)
                return 0;

            var data = new DataObject(DataFormats.UnicodeText, selection);
            Clipboard.SetDataObject(data, true, 5, 10);
            return 0;
        }
        catch (Exception)
        {
            Console.Error.WriteLine("cmux-copy-windows: could not copy the selection");
            return 1;
        }
    }
}
