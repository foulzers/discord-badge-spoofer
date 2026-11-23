using System;
using System.IO;
using System.Windows;
using FoulzDiscordBadgeSpoofer.Engine;
using FoulzDiscordBadgeSpoofer.Interface.Configuration;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;
using FoulzDiscordBadgeSpoofer.ViewModels;

namespace FoulzDiscordBadgeSpoofer;

public partial class App : Application
{
    public static App? Instance { get; private set; }

    public MainViewModel? Model { get; private set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Instance = this;
        AppPaths.EnsureDirectories();

        palette.apply(Resources);
        DispatcherUnhandledException += OnUnhandled;

        if (e.Args.Contains("--selftest"))
        {
            await SelfTest.Run();
            Shutdown();
            return;
        }

        var window = new MainWindow();
        Model = new MainViewModel();
        window.DataContext = Model;
        window.BindPages();
        MainWindow = window;
        window.Show();

        var page = e.Args.FirstOrDefault(a => a.StartsWith("--page=", StringComparison.OrdinalIgnoreCase));
        if (page is not null) window.ShowPage(page[7..]);

        if (e.Args.Contains("--autostart")) window.PendingAutostart = true;
    }

    private void OnUnhandled(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            var path = Path.Combine(AppPaths.LogRoot, "app.log");
            File.AppendAllText(path, $"[{DateTime.Now:HH:mm:ss}] {e.Exception}\n");
        }
        catch
        {
        }
        e.Handled = true;
    }

    public void InvokeOnUi(Action action)
    {
        if (Dispatcher.CheckAccess()) action();
        else Dispatcher.BeginInvoke(action);
    }

    public T? FindVisual<T>(string name) where T : FrameworkElement
    {
        var root = MainWindow as DependencyObject;
        return root is null ? null : configuration.find<T>(root, name);
    }
}
