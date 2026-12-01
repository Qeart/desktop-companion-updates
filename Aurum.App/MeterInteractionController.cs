using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;
using System.Windows.Threading;

namespace Aurum;

/// <summary>Native pass-through for the whole layered meter; only a separate tiny unlock surface receives input.</summary>
internal sealed class MeterInteractionController : IDisposable
{
    private const int ExtendedStyle = -20;
    private const long Transparent = 0x20;
    private readonly Window _meter;
    private readonly Button _anchor;
    private readonly Action _unlock;
    private Window? _lock;
    private nint _handle;
    private Native.Rect _lastRect;
    private bool _syncing, _disposed;
    internal bool IsLocked { get; private set; }

    internal MeterInteractionController(Window meter, Button anchor, Action unlock)
    {
        _meter = meter; _anchor = anchor; _unlock = unlock;
        meter.SourceInitialized += SourceReady;
        meter.IsVisibleChanged += VisibilityChanged;
        meter.LayoutUpdated += LayoutChanged;
        meter.LocationChanged += PositionChanged;
        meter.SizeChanged += SizeChanged;
        meter.StateChanged += PositionChanged;
    }
    private void SourceReady(object? sender, EventArgs e) => ApplyNative();
    private void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs e) => Synchronize();
    private void LayoutChanged(object? sender, EventArgs e) { if (IsLocked) Synchronize(); }
    private void PositionChanged(object? sender, EventArgs e) { if (IsLocked) Synchronize(); }
    private void SizeChanged(object sender, SizeChangedEventArgs e) { if (IsLocked) Synchronize(); }

    internal void SetLocked(bool locked)
    {
        IsLocked = locked;
        _meter.ResizeMode = locked ? ResizeMode.NoResize : ResizeMode.CanResizeWithGrip;
        _anchor.Visibility = locked ? Visibility.Hidden : Visibility.Visible;
        ApplyNative(); Synchronize();
    }
    private void ApplyNative()
    {
        var hwnd = new WindowInteropHelper(_meter).Handle;
        if (hwnd == 0) return;
        var style = Native.GetWindowLongPtr(hwnd, ExtendedStyle).ToInt64();
        var wanted = IsLocked ? style | Transparent : style & ~Transparent;
        if (style != wanted) Native.SetWindowLongPtr(hwnd, ExtendedStyle, (nint)wanted);
    }
    private void EnsureLock()
    {
        if (_lock != null) return;
        var button = new Button { Padding = new Thickness(2), BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Color.FromArgb(1,16,18,21)), Cursor = Cursors.Hand,
            ToolTip = "Odblokuj licznik · Ctrl+Shift+L",
            Content = new Path { Data = Geometry.Parse("M4,7 L4,4 A4,4 0 0 1 12,4 L12,7 M3,7 L13,7 13,16 3,16 Z M8,10 L8,13"),
                Stroke = new SolidColorBrush(Color.FromRgb(230,190,106)), StrokeThickness = 1.5, Stretch = Stretch.Uniform } };
        button.Click += (_, _) => _unlock();
        _lock = new Window { Title = "Aurum · odblokuj licznik", Width = 16, Height = 16, Left = _meter.Left, Top = _meter.Top,
            Owner = _meter, Content = button, WindowStyle = WindowStyle.None, AllowsTransparency = true,
            Background = Brushes.Transparent, ShowActivated = false, ShowInTaskbar = false, Topmost = true,
            ResizeMode = ResizeMode.NoResize, Focusable = false };
        _lock.SourceInitialized += (_, _) => {
            _handle = new WindowInteropHelper(_lock).Handle;
            Native.SetWindowLongPtr(_handle, ExtendedStyle, Native.GetWindowLongPtr(_handle, ExtendedStyle) | 0x08000000 | 0x80);
        };
        _lock.DpiChanged += (_, _) => _meter.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Synchronize));
    }
    private void Synchronize()
    {
        if (_disposed || _syncing) return;
        if (!IsLocked || !_meter.IsVisible || !_meter.IsLoaded || _meter.WindowState == WindowState.Minimized) { _lock?.Hide(); return; }
        // Changing ResizeMode can temporarily detach the content while WPF
        // rebuilds its resize-grip template. The next layout supplies its HWND.
        if (PresentationSource.FromVisual(_anchor) == null || _anchor.ActualWidth <= 0 || _anchor.ActualHeight <= 0) return;
        _syncing = true;
        try {
            ApplyNative();
            EnsureLock();
            var start = _anchor.PointToScreen(new Point(0,0));
            var end = _anchor.PointToScreen(new Point(_anchor.ActualWidth,_anchor.ActualHeight));
            var rect = new Native.Rect { Left = (int)Math.Round(start.X), Top = (int)Math.Round(start.Y),
                Right = (int)Math.Round(end.X), Bottom = (int)Math.Round(end.Y) };
            var showing = !_lock!.IsVisible;
            if (showing) _lock.Show();
            if (_handle != 0 && (showing || rect.Left != _lastRect.Left || rect.Top != _lastRect.Top ||
                rect.Right != _lastRect.Right || rect.Bottom != _lastRect.Bottom)) {
                Native.SetWindowPos(_handle, -1, rect.Left, rect.Top, Math.Max(1,rect.Right-rect.Left), Math.Max(1,rect.Bottom-rect.Top), 0x10);
                _lastRect = rect;
            }
        } finally { _syncing = false; }
    }
    public void Dispose()
    {
        if (_disposed) return; _disposed = true;
        _meter.SourceInitialized -= SourceReady; _meter.IsVisibleChanged -= VisibilityChanged; _meter.LayoutUpdated -= LayoutChanged;
        _meter.LocationChanged -= PositionChanged; _meter.SizeChanged -= SizeChanged; _meter.StateChanged -= PositionChanged;
        _lock?.Close(); _lock = null;
    }
}
