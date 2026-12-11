using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EchosHud;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Bug 13: nur eine Instanz. Startet man ECHOS erneut, wird das vorhandene Fenster nach vorn geholt.
        using var mutex = new Mutex(true, "ECHOS.SingleInstance.6f1c", out bool isFirst);
        if (!isFirst)
        {
            FocusExistingWindow();
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    private static void FocusExistingWindow()
    {
        try
        {
            Process self = Process.GetCurrentProcess();
            foreach (Process p in Process.GetProcessesByName(self.ProcessName))
            {
                if (p.Id == self.Id) continue;
                IntPtr h = p.MainWindowHandle;
                if (h == IntPtr.Zero) continue;
                if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
                SetForegroundWindow(h);
                break;
            }
        }
        catch { /* Fensterfokus ist optional */ }
    }

    private const int SW_RESTORE = 9;

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
}
