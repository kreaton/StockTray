using System;
using System.Windows.Forms;
using Velopack;

namespace StockTray
{
    internal static class Program
    {
        // Kept in a field so the mutex lives as long as the app does
        private static Mutex? _singleInstance;

        [STAThread]
        private static void Main()
        {
            // Must be the first thing to run: handles Velopack's install/update/uninstall hooks
            // and may exit the process. Don't swallow exceptions here.
            // It installs an update that was downloaded earlier, but not while another copy is open: that would close it.
            VelopackApp.Build()
                .SetAutoApplyOnStartup(!Updater.IsAnotherCopyRunning())
                .Run();

            _singleInstance = new Mutex(initiallyOwned: true, @"Local\StockTray.SingleInstance", out bool isFirst);
            if (!isFirst)
                return;

            // Check GitHub for a newer version in the background; it installs after the app closes.
            Updater.Start(TrayApplicationContext.RepoUrl);

            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // No main form — this app lives entirely in the system tray.
            Application.Run(new TrayApplicationContext());

            Updater.InstallOnExit();
        }
    }
}
