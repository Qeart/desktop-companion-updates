using System.IO;
using System.Windows.Threading;
using AionMeter.Core.Events;
using AionMeter.Core.Pets;

namespace Aurum;

internal sealed class GenusInsightAdviceController : IDisposable
{
    private readonly UserSettings _settings;
    private readonly Func<GameClass> _class;
    private readonly Func<bool> _suppressed;
    private readonly GenusInsightCatalog _catalog = GenusInsightCatalog.Load(Path.Combine(AppContext.BaseDirectory, "data", "genus-insight-advice.json"));
    private readonly GenusInsightScreenReader _reader;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private GenusInsightAdviceWindow? _window;
    private GenusInsightPanel? _panel;
    private bool _disposed, _busy;
    private int _generation;
    internal bool HasView => _window?.IsVisible == true;
    internal object DiagnosticState => new { Enabled = _settings.ShowItemAdvice, Visible = HasView, Class = _class().ToString(), Profile = "PvE DPS", Panel = _panel, CatalogError = _catalog.Error, Reader = _reader.DiagnosticState };
    internal GenusInsightAdviceController(UserSettings settings, Func<GameClass> playerClass, Func<bool> suppressed)
    {
        _settings = settings; _class = playerClass; _suppressed = suppressed; _reader = new(_catalog);
        _reader.Updated += () => _timer.Dispatcher.BeginInvoke(() => { if (!_disposed) _ = Tick(); });
        _timer.Tick += async (_, _) => await Tick(); _timer.Start();
    }
    internal void RefreshEnabled() { _generation++; if (!_settings.ShowItemAdvice) _window?.Hide(); else _ = Tick(); }
    private async Task Tick()
    {
        if (_disposed) return;
        var game = _settings.ShowItemAdvice && !_suppressed() && _class() != GameClass.Unknown ? GameWindowAccess.ForegroundGame() : null;
        if (game == null) { _generation++; _window?.Hide(); return; }
        if (_busy) return; _busy = true; var generation = _generation;
        try {
            var panel = await Task.Run(() => _reader.Poll(game.Value));
            if (_disposed || generation != _generation) return;
            if (!_settings.ShowItemAdvice || _suppressed() || Native.GetForegroundWindow() != game.Value.Handle) { _window?.Hide(); return; }
            _panel = panel; var advice = panel == null ? null : _catalog.For(_class(), panel);
            if (advice == null) { _window?.Hide(); return; }
            _window ??= new(); _window.Present(panel!, advice, game.Value);
        }
        catch (Exception) { if (!_disposed) _window?.Hide(); }
        finally { _busy = false; }
    }
    public void Dispose() { _disposed = true; _generation++; _timer.Stop(); _reader.Dispose(); _window?.Close(); }
}
