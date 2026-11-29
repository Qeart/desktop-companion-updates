using AionMeter.Core.Events;

namespace AionMeter.Core.Resources;

public sealed record DungeonEnergySnapshot(uint? Basic, uint? Charged, long Timestamp, string Stage)
{
    public uint? Total => Basic is { } basic && Charged is { } charged ? basic + charged : null;
    public string LastChange { get; init; } = "AwaitingServer";
    public bool AwaitingSelfRecord { get; init; }
}

/// <summary>
/// Session-only resource ledger, fed directly by decoded server events. The resource belongs to a named character,
/// not their temporary actor id. A new full list awaits a self record; map loads and incomplete metadata do not erase it.
/// </summary>
public sealed class DungeonEnergyTracker
{
    private sealed record Character(string Name, int Server);
    private readonly object _gate = new();
    private Character? _self, _owner;
    private DungeonEnergyEvent? _value;
    private bool _awaitingSelf;
    private long _latest, _identityAt;
    private string _reason = "AwaitingServer";

    public void Process(GameEvent ev)
    {
        lock (_gate) {
            switch (ev) {
                case DungeonEnergyEvent energy when energy.TimeMs >= _latest:
                    _latest = energy.TimeMs;
                    if (energy.FullList) { _owner = null; _awaitingSelf = true; }
                    _value = energy.Basic != null && energy.Charged != null ? energy : null;
                    _reason = _value == null ? "UnreadableList" : energy.FullList ? "ResourceList" : "ResourceUpdate";
                    if (!energy.FullList && !_awaitingSelf) {
                        _owner = _self;
                        if (_self == null) _awaitingSelf = true;
                    }
                    break;
                case SelfIdentifiedEvent own when own.TimeMs >= _identityAt:
                    // Missing names cannot revoke an already known resource owner or bind a login list.
                    if (string.IsNullOrWhiteSpace(own.Name)) { _reason = "UnnamedSelfIgnored"; break; }
                    _identityAt = own.TimeMs;
                    var character = new Character(own.Name.Trim().ToUpperInvariant(), own.ServerId);
                    if (_awaitingSelf || _owner == null) {
                        _owner = character; _awaitingSelf = false; _reason = "IdentityBound";
                    } else if (SameCharacter(_owner, character)) {
                        if (_owner.Server == 0 && character.Server > 0) _owner = character;
                        _reason = "SameCharacter";
                    } else {
                        // Hide a different character's balance, but never destroy it on a transient identity update.
                        // Only a new resource list/update or an explicit capture reset changes the stored balance.
                        _reason = _owner.Name == character.Name ? "DifferentServerHidden" : "DifferentCharacterHidden";
                    }
                    _self = character;
                    break;
                case ZoneChangedEvent:
                case LocalIdentityLostEvent:
                    _reason = "MapTransitionCarried";
                    break;
            }
        }
    }

    private static bool SameCharacter(Character owner, Character current) => owner.Name == current.Name &&
        (owner.Server == 0 || current.Server == 0 || owner.Server == current.Server);

    public void Reset()
    {
        lock (_gate) {
            _self = _owner = null; _value = null; _awaitingSelf = false;
            _latest = _identityAt = 0; _reason = "CaptureReset";
        }
    }

    public DungeonEnergySnapshot Snapshot()
    {
        lock (_gate) {
            var confirmed = _value != null && !_awaitingSelf && _self != null && _owner != null && SameCharacter(_owner, _self);
            var stage = confirmed ? "Confirmed" : _value == null ? "AwaitingServer" :
                _awaitingSelf || _self == null ? "AwaitingIdentity" : "AwaitingCharacterResource";
            return new(confirmed ? _value!.Basic : null, confirmed ? _value!.Charged : null,
                _value?.TimeMs ?? _latest, stage) { LastChange = _reason, AwaitingSelfRecord = _awaitingSelf };
        }
    }
}
