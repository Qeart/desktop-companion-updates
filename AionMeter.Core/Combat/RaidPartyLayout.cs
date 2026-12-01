using AionMeter.Core.Events;
using AionMeter.Core.Game;

namespace AionMeter.Core.Combat;

public sealed record RaidParty(uint Key, bool IsOwn, IReadOnlyList<uint> Actors);

/// <summary>Separate party rosters establish membership; ranking order and a flat force slot do not.</summary>
public static class RaidPartyLayout
{
    public static IReadOnlyList<RaidParty> Read(EncounterSnapshot snapshot)
    {
        if (snapshot.OwnPartyKey is not { } ownKey) return [];
        var self = snapshot.Combatants.FirstOrDefault(c => c.IsSelf);
        if (self == null) return [];
        var rosters = snapshot.PartyRosters.GroupBy(r => r.GroupId)
            .Select(g => g.OrderByDescending(r => r.TimeMs).First()).Where(Valid).ToArray();
        var own = rosters.FirstOrDefault(r => r.GroupId == ownKey && r.Members.Any(m => Matches(m, self)));
        if (own == null) return [];
        // Numbering is local: own party first. It does not claim a wire subgroup number.
        var candidates = new[] { own }.Concat(rosters.Where(r => r.GroupId != ownKey &&
            GameData.IsDungeonMap(snapshot.MapId) && r.MapId == snapshot.MapId &&
            !r.Members.Any(m => own.Members.Any(o => SameIdentity(m, o)))).OrderBy(r => r.GroupId)).ToArray();
        var assignments = new Dictionary<uint, uint>();
        foreach (var player in snapshot.Combatants.Where(c => !c.IsUnknownSummons)) {
            var matches = candidates.Where(r => r.Members.Any(m => Matches(m, player))).ToArray();
            // Ambiguous names/overlapping records are not a reason to guess a party.
            if (matches.Length != 1) continue;
            var roster = matches[0];
            if (roster.Members.Count(m => Matches(m, player)) != 1) continue;
            assignments[player.ActorId] = roster.GroupId;
        }
        return candidates.Select(r => new RaidParty(r.GroupId, r.GroupId == ownKey,
            assignments.Where(a => a.Value == r.GroupId).Select(a => a.Key).ToArray()))
            .Where(p => p.Actors.Count > 0).ToArray();
    }

    private static bool Valid(PartyRosterEvent r) => r.Complete && r.GroupId != 0 && r.Capacity is >= 1 and <= 5 &&
        r.Members.Count is > 0 and <= 5 && r.Members.Count <= r.Capacity &&
        r.Members.All(m => m.ServerId > 0 && !string.IsNullOrWhiteSpace(m.Name) && m.Slot >= 1 && m.Slot <= r.Capacity) &&
        r.Members.Select(m => m.Slot).Distinct().Count() == r.Members.Count &&
        r.Members.Select(m => (m.Name.Trim().ToUpperInvariant(), m.ServerId)).Distinct().Count() == r.Members.Count;

    private static bool Matches(PartyMemberInfo m, CombatantSnapshot p) =>
        string.Equals(m.Name.Trim(), p.Name.Trim(), StringComparison.OrdinalIgnoreCase) && (p.ServerId == 0 || p.ServerId == m.ServerId);
    private static bool SameIdentity(PartyMemberInfo a, PartyMemberInfo b) => a.ServerId == b.ServerId &&
        string.Equals(a.Name.Trim(), b.Name.Trim(), StringComparison.OrdinalIgnoreCase);
}
