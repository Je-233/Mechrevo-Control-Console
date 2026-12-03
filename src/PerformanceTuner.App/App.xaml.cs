using Microsoft.UI.Xaml;

namespace PerformanceTuner.App;

public partial class App : Application
{
    internal static DevDiagnosticLog? DevLog { get; private set; }
    internal static bool DevDiagnosticsEnabled { get; private set; }
    internal static string? DevLogStartupError { get; private set; }
    private MainWindow? _window;
    public App()
    {
        var directory = Environment.GetEnvironmentVariable("PERFORMANCE_TUNER_DEV_LOG_DIRECTORY");
        DevDiagnosticsEnabled = !string.IsNullOrWhiteSpace(directory);
        DevLog = DevDiagnosticLog.TryCreate(directory, out var error);
        DevLogStartupError = error;
        if (DevDiagnosticsEnabled)
        {
            DevLog?.Write("app.started", new
            {
                feature = "dev-mode-selection-diagnostics-v1",
                buildId = typeof(App).Assembly.ManifestModule.ModuleVersionId,
                version = typeof(App).Assembly.GetName().Version?.ToString(),
                baseDirectory = AppContext.BaseDirectory
            });
            UnhandledException += (_, e) => DevLog?.Write("app.unhandled_exception", new { exception = e.Exception.ToString() });
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                DevLog?.Write("app.domain_unhandled_exception", new { exception = e.ExceptionObject.ToString(), terminating = e.IsTerminating });
            DebugSettings.BindingFailed += (_, e) => DevLog?.Write("binding.failed", new { message = e.Message });
        }
        InitializeComponent();
    }
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        DevLog?.Write("app.launched");
        _window = new MainWindow();
        _window.Activate();
    }
}
