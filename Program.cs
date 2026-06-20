using System;
using System.Threading;
using System.Windows.Forms;

namespace IPTVPlayer;

internal static class Program
{
    private const string SingleInstanceMutexName = "StreetStream.SingleInstance";
    private const string ShowExistingInstanceEventName = "StreetStream.ShowExistingInstance";

    [STAThread]
    private static void Main()
    {
        using var showExistingInstanceEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowExistingInstanceEventName);
        using var singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            showExistingInstanceEvent.Set();
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show($"Uventet fejl:\n\n{e.Exception}", "StreetStream - Fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            MessageBox.Show($"Kritisk fejl:\n\n{e.ExceptionObject}", "StreetStream - Kritisk fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        ApplicationConfiguration.Initialize();
        var mainForm = new MainForm();
        StartExistingInstanceActivationListener(mainForm, showExistingInstanceEvent);
        Application.Run(mainForm);
    }

    private static void StartExistingInstanceActivationListener(MainForm mainForm, EventWaitHandle showExistingInstanceEvent)
    {
        var activationThread = new Thread(() =>
        {
            while (!mainForm.IsDisposed)
            {
                showExistingInstanceEvent.WaitOne();
                if (mainForm.IsDisposed)
                {
                    return;
                }

                try
                {
                    mainForm.BeginInvoke((Action)mainForm.RestoreFromExternalActivation);
                }
                catch
                {
                    return;
                }
            }
        })
        {
            IsBackground = true,
            Name = "StreetStream existing instance activation"
        };
        activationThread.Start();
    }
}
