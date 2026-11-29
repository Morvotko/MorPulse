namespace SicaklikGosterge;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SicaklikGosterge-PencereAc");
        using var instance = new Mutex(true, @"Local\SicaklikGosterge", out bool firstInstance);
        if (!firstInstance)
        {
            showRequest.Set();
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using var context = new MonitorContext();
        RegisteredWaitHandle listener = ThreadPool.RegisterWaitForSingleObject(showRequest,
            (_, _) => context.RequestPanel(), null, Timeout.Infinite, executeOnlyOnce: false);
        try
        {
            Application.Run(context);
        }
        finally
        {
            using var finished = new ManualResetEvent(false);
            if (listener.Unregister(finished))
                finished.WaitOne();
        }
    }
}
