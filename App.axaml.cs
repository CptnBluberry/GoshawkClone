using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CBE_Speaker_Manager.ViewModels;
using CBE_Speaker_Manager.Views;
using CBE_Speaker_Manager.Services;

namespace CBE_Speaker_Manager;

public partial class App : Application
{
    public override void Initialize()
    {
        // Load environment variables from .env file
        DotEnvLoader.Load();
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}