using MiddleClickBlocker.UI;

namespace MiddleClickBlocker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var singleInstanceMutex = new Mutex(true, @"Local\MiddleFunction_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Middle... Function is already running in the system tray.",
                "Middle... Function",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
