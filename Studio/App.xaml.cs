using System.Windows;
using System.Windows.Threading;
using ExpansionStore.App.Data;
using ExpansionStore.App.Windows;

namespace ExpansionStore.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += ShowError;

        MainWindow window = new MainWindow(AppSettings.Load());
        MainWindow = window;
        window.Show();
        window.FindInstallOnStart();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ImageTool.CleanUp();
        base.OnExit(e);
    }

    private static void ShowError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, "Something went wrong", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
