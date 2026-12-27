namespace SysGlance.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var sessionMutex = new Mutex(false, @"Local\SysGlance.6F3E19F2-2BFB-4B18-A60B-11DA07779269");
        if (!TryAcquire(sessionMutex))
        {
            MessageBox.Show("SysGlance is already running. Look for it in the notification area or its overflow menu.",
                "SysGlance", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var context = new MonitorContext();
            Application.Run(context);
        }
        finally
        {
            sessionMutex.ReleaseMutex();
        }
    }

    private static bool TryAcquire(Mutex mutex)
    {
        try { return mutex.WaitOne(0); }
        catch (AbandonedMutexException) { return true; }
    }
}
