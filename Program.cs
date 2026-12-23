using Avalonia;
using System;
using QuestPDF.Infrastructure;

namespace CBE_Speaker_Manager;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) 
    {
        // Set QuestPDF license to Evaluation mode (adds watermark for testing)
        // For production, use: LicenseType.Community, LicenseType.Professional, or LicenseType.Enterprise
        QuestPDF.Settings.License = LicenseType.Evaluation;
        
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
