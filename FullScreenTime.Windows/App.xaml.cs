using System.Windows;
using System.Windows.Threading;

namespace FullScreenTime.Windows;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Prevent transient UI exceptions (such as display or theme transitions) from terminating the clock silently.
        System.Diagnostics.Debug.WriteLine($"Unhandled UI exception: {e.Exception.GetType().Name}: {e.Exception.Message}");
        e.Handled = true;
    }
}
