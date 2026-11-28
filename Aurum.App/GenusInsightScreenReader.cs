using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using AionMeter.Core.Pets;
using OpenCvSharp;
using CvRect = OpenCvSharp.Rect;

namespace Aurum;

internal sealed class GenusInsightScreenReader : IDisposable
{
    private sealed record Probe(CvRect Bounds, byte[] Pixels)
    {
        internal static Probe Read(Mat source, CvRect bounds)
        {
            using var region = new Mat(source, bounds); using var tiny = new Mat(); using var gray = new Mat();
            Cv2.CvtColor(region, gray, ColorConversionCodes.BGRA2GRAY);
            Cv2.Resize(gray, tiny, new OpenCvSharp.Size(Math.Min(160, bounds.Width), Math.Min(28, bounds.Height)), 0, 0, InterpolationFlags.Area);
            var bytes = new byte[tiny.Width * tiny.Height]; Marshal.Copy(tiny.Data, bytes, 0, bytes.Length); return new(bounds, bytes);
        }
        internal bool Matches(Mat source)
        {
            if (Bounds.Right > source.Width || Bounds.Bottom > source.Height) return false;
            var current = Read(source, Bounds).Pixels; long delta = 0; var changed = 0; var ink = 0; var changedInk = 0;
            var threshold = Math.Clamp(Math.Max(current.Max(), Pixels.Max()) * .6, 50, 140);
            for (var i = 0; i < current.Length; i++) {
                var difference = Math.Abs(current[i] - Pixels[i]); delta += difference; if (difference > 30) changed++;
                if (current[i] >= threshold || Pixels[i] >= threshold) { ink++; if (difference > 25) changedInk++; }
            }
            return delta <= current.Length * 4L && changed <= current.Length * .035 && (ink == 0 || changedInk <= ink * .1);
        }
    }
    private sealed record Layout(int Width, int Height, Probe Header, Probe[] Body, GenusInsightPanel? Panel);
    private readonly WindowsTextReader _ocr = new();
    private readonly GenusInsightCatalog _catalog;
    private volatile Layout? _layout;
    private volatile bool _disposed;
    private int _busy, _reads, _cacheHits;
    private long _nextRead, _readMs;
    private string _stage = "Idle", _error = "";
    private IReadOnlyList<ShopText> _lastRows = [];
    internal event Action? Updated;
    internal object DiagnosticState => new { Stage = _stage, Available = _ocr.Available, Busy = Volatile.Read(ref _busy) != 0, OcrReads = _reads, CacheHits = _cacheHits, OcrMilliseconds = _readMs, Error = _error };
    internal GenusInsightScreenReader(GenusInsightCatalog catalog) => _catalog = catalog;
    internal static CvRect HeaderArea(int width, int height)
    {
        var scale = height / 1080d; var x = Math.Max(0, (int)(width / 2d - 420 * scale)); var y = (int)(48 * scale);
        return new(x, y, Math.Min(width - x, (int)(840 * scale)), Math.Min(height - y, (int)(64 * scale)));
    }
    internal static CvRect BodyArea(int width, int height)
    {
        var scale = height / 1080d; var x = Math.Max(0, width - (int)(450 * scale)); var y = (int)(205 * scale);
        return new(x, y, Math.Min(width - x, (int)(440 * scale)), Math.Min(height - y, (int)(650 * scale)));
    }
    internal GenusInsightPanel? Poll(GameViewport game)
    {
        using var header = Capture(game, HeaderArea(game.Width, game.Height)); var saved = _layout;
        var matches = saved != null && saved.Width == game.Width && saved.Height == game.Height && saved.Header.Matches(header);
        if (matches && saved!.Panel == null) { _stage = "ClosedCache"; _cacheHits++; return null; }
        if (matches) {
            using var body = Capture(game, BodyArea(game.Width, game.Height));
            if (saved!.Body.All(p => p.Matches(body))) { _stage = "ImageCache"; _cacheHits++; return saved.Panel; }
            _stage = "RollOrBoardChanged"; Queue(game, header, body);
        }
        else {
            _stage = "OpeningOrClosed";
            var mean = Cv2.Mean(header);
            if ((mean.Val0 + mean.Val1 + mean.Val2) / 3 > 55) {
                _layout = new(game.Width, game.Height, Probe.Read(header, new(0, 0, header.Width, header.Height)), [], null);
                return null; // Genus has a dark header; do not OCR ordinary scenery
            }
            Queue(game, header, null);
        }
        return null; // never keep a tick for a row that has just changed
    }
    private void Queue(GameViewport game, Mat header, Mat? body)
    {
        if (_disposed || !_ocr.Available || _catalog.Error != null || Environment.TickCount64 < _nextRead || Interlocked.CompareExchange(ref _busy, 1, 0) != 0) return;
        var h = header.Clone(); var b = body?.Clone();
        _ = Task.Run(async () => {
            try { using (h) using (b) await Learn(game.Width, game.Height, h, b, () => Capture(game, BodyArea(game.Width, game.Height))); _error = ""; }
            catch (Exception e) { _error = e.GetType().Name + ": " + e.Message; _layout = null; }
            finally { _nextRead = Environment.TickCount64 + (_layout?.Panel != null ? 180 : 600); Interlocked.Exchange(ref _busy, 0); if (!_disposed) Updated?.Invoke(); }
        });
    }
    private async Task<GenusInsightPanel?> Learn(int width, int height, Mat header, Mat? body, Func<Mat> captureBody)
    {
        var clock = Stopwatch.StartNew(); _reads++;
        var headerRows = await _ocr.Read(header, Math.Clamp(2160d / height, 1, 3));
        var headerProbe = Probe.Read(header, new(0, 0, header.Width, header.Height));
        if (!GenusInsightPanelParser.IsHeader(string.Join(" ", headerRows.Select(r => r.Text)))) {
            if (!_disposed) _layout = new(width, height, headerProbe, [], null);
            _readMs = clock.ElapsedMilliseconds; return null;
        }
        if (headerRows.FirstOrDefault(r => GenusInsightPanelParser.IsHeader(r.Text)) is { } heading) {
            var x = Math.Max(0, (int)heading.X - 2); var y = Math.Max(0, (int)heading.Y - 2);
            headerProbe = Probe.Read(header, new(x, y, Math.Min(header.Width - x, (int)Math.Ceiling(heading.Width) + 5), Math.Min(header.Height - y, (int)Math.Ceiling(heading.Height) + 5)));
        }
        using var captured = body == null ? captureBody() : null; var source = body ?? captured!;
        var rows = await _ocr.Read(source, Math.Clamp(2160d / height, 1, 3));
        var scale = height / 1080d;
        var nameX = (int)(36 * scale); var nameY = (int)(100 * scale);
        using (var names = new Mat(source, new CvRect(nameX, nameY, source.Width - nameX - (int)(58 * scale), source.Height - nameY))) {
            var namesRows = await _ocr.Read(names, Math.Clamp(2700d / height, 1, 4));
            // Exclude lock icons and the numeric column. In the full panel they
            // can swallow short names such as HP, or add an "O" to a stat.
            rows = rows.Where(r => r.Y < nameY).Concat(namesRows.Select(r => r with { X = r.X + nameX, Y = r.Y + nameY })).ToArray();
        }
        var panel = GenusInsightPanelParser.Parse(rows, height, BodyArea(width, height).Y, _catalog);
        if (panel == null || panel.Rows.Count < 9) {
            var retry = await _ocr.Read(source, Math.Clamp(2700d / height, 1, 4));
            var retried = GenusInsightPanelParser.Parse(retry, height, BodyArea(width, height).Y, _catalog);
            if (retried?.Rows.Count > (panel?.Rows.Count ?? 0)) { rows = retry; panel = retried; }
        }
        var probes = rows.Where(r => r.Width > 8 && r.Height > 5).Select(r => {
            var x = Math.Clamp((int)r.X - 2, 0, source.Width - 1); var y = Math.Clamp((int)r.Y - 2, 0, source.Height - 1);
            return Probe.Read(source, new(x, y, Math.Clamp((int)Math.Ceiling(r.Width) + 5, 1, source.Width - x), Math.Clamp((int)Math.Ceiling(r.Height) + 5, 1, source.Height - y)));
        }).Take(30).ToArray();
        if (panel != null) probes = probes.Concat(panel.Rows.Select(r => {
            var x = Math.Clamp(nameX, 0, source.Width - 1); var y = Math.Clamp((int)(r.Y - BodyArea(width, height).Y - 16 * scale), 0, source.Height - 1);
            return Probe.Read(source, new(x, y, Math.Min(source.Width - x, (int)(270 * scale)), Math.Min(source.Height - y, (int)(32 * scale))));
        })).ToArray();
        _lastRows = rows;
        // A partial OCR failure is retried; a verified non-Genus header is negatively cached.
        if (!_disposed) _layout = panel == null ? null : new(width, height, headerProbe, probes, panel);
        _readMs = clock.ElapsedMilliseconds; return panel;
    }
    private static Mat Capture(GameViewport game, CvRect area)
    {
        using var bitmap = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap)) graphics.CopyFromScreen(game.X + area.X, game.Y + area.Y, 0, 0, bitmap.Size, CopyPixelOperation.SourceCopy);
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try { using var pixels = Mat.FromPixelData(bitmap.Height, bitmap.Width, MatType.CV_8UC4, data.Scan0, data.Stride); return pixels.Clone(); }
        finally { bitmap.UnlockBits(data); }
    }
    internal async Task<GenusInsightPanel?> CheckFile(string path)
    {
        using var raw = Cv2.ImRead(path, ImreadModes.Color); using var frame = new Mat(); Cv2.CvtColor(raw, frame, ColorConversionCodes.BGR2BGRA);
        using var header = new Mat(frame, HeaderArea(frame.Width, frame.Height)); using var body = new Mat(frame, BodyArea(frame.Width, frame.Height));
        return await Learn(frame.Width, frame.Height, header, body, () => body.Clone());
    }
    internal IReadOnlyList<ShopText> LastRows => _lastRows;
    internal object CheckCache(string path)
    {
        using var raw = Cv2.ImRead(path, ImreadModes.Color); using var image = new Mat(); Cv2.CvtColor(raw, image, ColorConversionCodes.BGR2BGRA);
        using var header = new Mat(image, HeaderArea(image.Width, image.Height)); using var body = new Mat(image, BodyArea(image.Width, image.Height));
        var layout = _layout; using var closed = Mat.Zeros(header.Size(), header.Type()).ToMat(); using var changed = body.Clone();
        if (layout?.Body.FirstOrDefault() is { } first) Cv2.Rectangle(changed, first.Bounds, Scalar.White, -1);
        using var shortChanged = body.Clone();
        if (layout?.Panel?.Rows.FirstOrDefault(r => r.Stat == null) is { } unread) {
            var scale = image.Height / 1080d; var y = (int)(unread.Y - BodyArea(image.Width, image.Height).Y);
            Cv2.Rectangle(shortChanged, new CvRect((int)(36 * scale), y - (int)(16 * scale), (int)(270 * scale), (int)(32 * scale)), Scalar.Black, -1);
            Cv2.PutText(shortChanged, "HP increase", new OpenCvSharp.Point((int)(42 * scale), y + (int)(5 * scale)), HersheyFonts.HersheySimplex, .45 * scale, Scalar.White, 1, LineTypes.AntiAlias);
        }
        return new { CacheMatches = layout != null && layout.Header.Matches(header) && layout.Body.All(p => p.Matches(body)),
            ClosedHidden = layout == null || !layout.Header.Matches(closed), ChangedHidden = layout == null || !layout.Body.All(p => p.Matches(changed)),
            ShortRowChangedHidden = layout == null || layout.Panel?.Rows.Any(r => r.Stat == null) != true || !layout.Body.All(p => p.Matches(shortChanged)), Probes = layout?.Body.Length };
    }
    public void Dispose() { _disposed = true; Updated = null; }
}
