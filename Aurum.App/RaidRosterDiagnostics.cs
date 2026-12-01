using System.IO;
using System.Text.Json;
using System.Threading.Channels;
using AionMeter.Core.Events;

namespace Aurum;

/// <summary>Bounded local roster-only evidence; disk work never runs on the capture thread.</summary>
internal sealed class RaidRosterDiagnostics : IDisposable
{
    private readonly string _path;
    private readonly Channel<string> _queue = Channel.CreateBounded<string>(new BoundedChannelOptions(32) {
        SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.DropOldest });
    private long _records;
    private string? _lastHex;
    private long _lastAt;
    internal long Records => Interlocked.Read(ref _records);

    internal RaidRosterDiagnostics(string path)
    {
        _path = path;
        _ = Task.Run(Write);
    }
    internal void Record(PartyRosterEvent roster, ReadOnlySpan<byte> raw)
    {
        var hex = Convert.ToHexString(raw);
        if (hex == _lastHex && roster.TimeMs - _lastAt < 5000) return;
        _lastHex = hex; _lastAt = roster.TimeMs;
        if (_queue.Writer.TryWrite(JsonSerializer.Serialize(new { Roster = roster, Hex = hex }))) Interlocked.Increment(ref _records);
    }
    private async Task Write()
    {
        await foreach (var line in _queue.Reader.ReadAllAsync()) {
            try {
                if (File.Exists(_path) && new FileInfo(_path).Length >= 1_048_576)
                    File.Move(_path, _path + ".previous", true);
                await File.AppendAllTextAsync(_path, line + Environment.NewLine);
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
    public void Dispose() => _queue.Writer.TryComplete();
}
