using System.Windows;
using AegisLock.Core;

namespace AegisLock.Guard;

public partial class App : Application
{
    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _mutex = new Mutex(true, @"Local\AegisLock_Guard_v1", out bool isNew);
        if (!isNew)
        {
            Shutdown();
            return;
        }

        var (state, _) = ConfigStore.LoadStateVerified();
        if (!state.Active)
        {
            Shutdown();
            return;
        }

        var hud = new MainWindow();
        hud.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _mutex?.ReleaseMutex(); } catch { }
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
