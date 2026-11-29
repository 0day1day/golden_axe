using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace GoldenAxe;

internal sealed class App : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var args = desktop.Args ?? [];
            desktop.MainWindow = new GameWindow(
                Array.Exists(args, a => a == "--demo"), !Array.Exists(args, a => a == "--mute"));
        }
        base.OnFrameworkInitializationCompleted();
    }
}
