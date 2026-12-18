using System.Windows;
using System.Windows.Threading;

namespace Kolinsky;

public partial class App : Application
{
    // Held while the app runs, so Kolinsky.Mcp.exe knows not to start a second copy.
    private Mutex? _running;

    protected override void OnStartup(StartupEventArgs e)
    {
        _running = new Mutex(false, Kolinsky.Core.AppPaths.AppMutexName);
        DispatcherUnhandledException += OnUnhandled;
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _running?.Dispose();
        base.OnExit(e);
    }

    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, "Kolinsky", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
