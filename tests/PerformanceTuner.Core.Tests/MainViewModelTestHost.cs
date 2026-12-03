// Test-only UI dispatcher; this console assembly never initializes WinUI or hardware.
namespace Microsoft.UI.Dispatching
{
    public sealed class DispatcherQueue
    {
        public bool HasThreadAccess => true;
        public bool TryEnqueue(Action action) { action(); return true; }
    }
}
namespace PerformanceTuner.App
{
    internal static class App
    {
        internal static bool DevDiagnosticsEnabled => false;
        internal static DevDiagnosticLog? DevLog => null;
    }
}
