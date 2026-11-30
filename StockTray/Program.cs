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
            VelopackApp.Build().Run();

            _singleInstance = new Mutex(initiallyOwned: true, @"Local\StockTray.SingleInstance", out bool isFirst);
            if (!isFirst)
                return;

            // Check GitHub for a newer version in the background; it installs after the app closes.
            BackgroundUpdate.Start(TrayApplicationContext.RepoUrl);

            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // No main form — this app lives entirely in the system tray.
            Application.Run(new TrayApplicationContext());

            BackgroundUpdate.ApplyOnExit();
        }
    }
}
