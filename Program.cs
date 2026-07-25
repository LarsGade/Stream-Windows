using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace IPTVPlayer;

internal static class Program
{
    private const string SingleInstanceMutexName = "Stream.SingleInstance";
    private const string ShowExistingInstanceEventName = "Stream.ShowExistingInstance";

    [STAThread]
    private static void Main(string[] args)
    {
        // WinForms must be initialized before any reset error is shown. Showing a
        // MessageBox first initializes text rendering implicitly and makes the later
        // ApplicationConfiguration.Initialize call fail.
        ApplicationConfiguration.Initialize();

        using var showExistingInstanceEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowExistingInstanceEventName);
        using var singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var isFirstInstance);
        var restartRequested = args.Any(arg => string.Equals(arg, "--restart", StringComparison.OrdinalIgnoreCase));
        var resetAppStateRequested = args.Any(arg => string.Equals(arg, "--reset-app-state", StringComparison.OrdinalIgnoreCase));
        if (!isFirstInstance)
        {
            var restartCanContinue = false;
            if (restartRequested)
            {
                try
                {
                    restartCanContinue = singleInstanceMutex.WaitOne(TimeSpan.FromSeconds(10));
                }
                catch (AbandonedMutexException)
                {
                    restartCanContinue = true;
                }
            }

            if (!restartCanContinue)
            {
                showExistingInstanceEvent.Set();
                return;
            }
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MainForm.ShowAppMessage($"Uventet fejl:\n\n{e.Exception}", "Stream - Fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            MainForm.ShowAppMessage($"Kritisk fejl:\n\n{e.ExceptionObject}", "Stream - Kritisk fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);

        if (resetAppStateRequested)
        {
            try
            {
                DeleteAppStateDirectories();
            }
            catch (Exception ex)
            {
                MainForm.ShowAppMessage($"Stream kunne ikke nulstilles helt.\n\n{ex.Message}", "Nulstil app", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        using var shutdownEvent = new ManualResetEvent(false);
        var startedWithWindows = args.Any(arg => string.Equals(arg, "--windows-startup", StringComparison.OrdinalIgnoreCase));
        var mainForm = new MainForm(startedWithWindows);
        var activationThread = StartExistingInstanceActivationListener(mainForm, showExistingInstanceEvent, shutdownEvent);
        Application.Run(mainForm);
        shutdownEvent.Set();
        activationThread.Join(TimeSpan.FromSeconds(1));
    }

    private static void DeleteAppStateDirectories()
    {
        var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        foreach (var folderName in new[] { "Stream", "StreetStream", "GadeStream", "GADE Streaming", "Streamy", "IPTVPlayer" })
        {
            var path = Path.Combine(appDataFolder, folderName);
            if (Directory.Exists(path))
            {
                DeleteDirectoryWithRetry(path);
            }
        }
    }

    private static void DeleteDirectoryWithRetry(string path)
    {
        const int maximumAttempts = 20;
        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            try
            {
                Directory.Delete(path, recursive: true);
                return;
            }
            catch (IOException) when (attempt < maximumAttempts)
            {
                Thread.Sleep(250);
            }
            catch (UnauthorizedAccessException) when (attempt < maximumAttempts)
            {
                Thread.Sleep(250);
            }
        }
    }

    private static Thread StartExistingInstanceActivationListener(
        MainForm mainForm,
        EventWaitHandle showExistingInstanceEvent,
        WaitHandle shutdownEvent)
    {
        var activationThread = new Thread(() =>
        {
            var waitHandles = new[] { showExistingInstanceEvent, shutdownEvent };
            while (true)
            {
                var signaledIndex = WaitHandle.WaitAny(waitHandles);
                if (signaledIndex == 1 || mainForm.IsDisposed)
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
            Name = "Stream existing instance activation"
        };
        activationThread.Start();
        return activationThread;
    }
}
