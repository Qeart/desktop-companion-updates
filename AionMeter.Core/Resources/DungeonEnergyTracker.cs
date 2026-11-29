using AionMeter.Core.Events;

namespace AionMeter.Core.Resources;

public sealed record DungeonEnergySnapshot(uint? Basic, uint? Charged, long Timestamp, string Stage)
{
    public uint? Total => Basic is { } basic && Charged is { } charged ? basic + charged : null;
    public string LastChange { get; init; } = "AwaitingServer";
}

/// <summary>Session-only local resource. Identity transitions hide carried values; no estimates or cross-character cache.</summary>
public sealed class DungeonEnergyTracker
{
    private readonly object _gate = new();
    private string? _self, _owner;
    private uint _selfActor;
    private DungeonEnergyEvent? _value, _pending;
    private long _latest;
    private long _identityAt;
    private string _reason = "AwaitingServer";

    public void Process(GameEvent ev)
    {
        lock (_gate) {
            switch (ev) {
                case DungeonEnergyEvent energy when energy.TimeMs >= _latest:
                    _latest = energy.TimeMs;
                    _reason = energy.Basic == null ? "UnreadableList" : energy.FullList ? "ResourceList" : "ResourceUpdate";
                    if (energy.Basic is null || energy.Charged is null) { _value = _pending = null; _owner = null; break; }
                    _value = energy; _owner = _self;
                    _pending = energy.FullList || _self == null ? energy : null;
                    break;
                case LocalIdentityLostEvent lost when lost.TimeMs >= _identityAt:
                    _identityAt = lost.TimeMs;
                    _self = null;
                    _selfActor = 0;
                    _reason = "IdentitySuspended";
                    // Login resources can precede several map/actor notifications. The next identity
                    // confirms this pending list; expiry is checked there, not against a two-second load time.
                    break;
                case SelfIdentifiedEvent own when own.TimeMs >= _identityAt:
                    _identityAt = own.TimeMs;
                    var key = own.ServerId > 0 && !string.IsNullOrWhiteSpace(own.Name)
                        ? own.ServerId + ":" + own.Name.Trim().ToUpperInvariant() : "actor:" + own.ActorId;
                    if (_selfActor == own.ActorId && _self?.StartsWith("actor:", StringComparison.Ordinal) == true && _owner == _self)
                        _owner = key; // A later spawn can name the already-confirmed local actor.
                    if (_pending is { } pending && own.TimeMs >= pending.TimeMs && own.TimeMs - pending.TimeMs <= 30_000) {
                        _value = pending; _owner = key; _reason = "IdentityBound";
                    } else if (_owner != key) { _value = null; _owner = null; _reason = "DifferentIdentity"; }
                    else _reason = "SameIdentity";
                    _pending = null; _self = key; _selfActor = own.ActorId;
                    break;
            }
        }
    }

    public void Reset()
    {
        lock (_gate) { _self = _owner = null; _selfActor = 0; _value = _pending = null; _latest = _identityAt = 0; _reason = "CaptureReset"; }
    }

    public DungeonEnergySnapshot Snapshot()
    {
        lock (_gate) {
            if (_value != null && _self != null && _owner == _self)
                return new(_value.Basic, _value.Charged, _value.TimeMs, "Confirmed") { LastChange = _reason };
            return new(null, null, _value?.TimeMs ?? _latest, _value != null ? "AwaitingIdentity" : "AwaitingServer") { LastChange = _reason };
        }
    }
}
