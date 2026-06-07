using System;
using System.Windows.Forms;

namespace IPTVPlayer;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show($"Uventet fejl:\n\n{e.Exception}", "GADE Streaming - Fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            MessageBox.Show($"Kritisk fejl:\n\n{e.ExceptionObject}", "GADE Streaming - Kritisk fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
