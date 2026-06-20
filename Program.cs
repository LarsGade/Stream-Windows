using System;
using System.Threading;
using System.Windows.Forms;

namespace IPTVPlayer;

internal static class Program
{
    private const string SingleInstanceMutexName = "StreetStream.SingleInstance";

    [STAThread]
    private static void Main()
    {
        using var singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show($"Uventet fejl:\n\n{e.Exception}", "StreetStream - Fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            MessageBox.Show($"Kritisk fejl:\n\n{e.ExceptionObject}", "StreetStream - Kritisk fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
