using AionMeter.Core.Events;
using AionMeter.Core.Game;

namespace AionMeter.Core.Combat;

public sealed record RaidParty(uint Key, bool IsOwn, IReadOnlyList<uint> Actors, int Number = 0);

/// <summary>Roster membership/slots establish columns independently of combat ranking.</summary>
public static class RaidPartyLayout
{
    private sealed record Bucket(uint Key, int Number, bool IsOwn, IReadOnlyList<PartyMemberInfo> Members);

    public static IReadOnlyList<RaidParty> Read(EncounterSnapshot snapshot)
    {
        if (snapshot.OwnPartyKey is not { } ownKey) return [];
        var self = snapshot.Combatants.FirstOrDefault(c => c.IsSelf);
        var rosters = snapshot.PartyRosters.GroupBy(r => r.GroupId)
            .Select(g => g.OrderByDescending(r => r.TimeMs).First()).Where(Valid).ToArray();
        // OwnPartyKey was confirmed by GroupMembership independently of damage.
        // A spectating/dead owner need not have a row in this encounter.
        var own = rosters.FirstOrDefault(r => r.GroupId == ownKey &&
            (self == null || r.Members.Any(m => Matches(m, self))));
        if (own == null) return [];
        Bucket[] candidates;
        if (own.Capacity == 10) {
            // This wire variant numbers the ten force positions continuously.
            // Keep the original slot, including vacancies; never chunk the DPS list.
            if (!GameData.IsDungeonMap(snapshot.MapId) || own.MapId != snapshot.MapId) return [];
            candidates = own.Members.GroupBy(m => (m.Slot - 1) / 5 + 1).OrderBy(g => g.Key)
                .Select(g => new Bucket(own.GroupId, g.Key,
                    self != null && g.Any(m => Matches(m, self)), g.ToArray())).ToArray();
        } else {
            // Separate party keys retain local numbering, own party first.
            candidates = new[] { own }.Concat(rosters.Where(r => r.GroupId != ownKey && r.Capacity <= 5 &&
                GameData.IsDungeonMap(snapshot.MapId) && r.MapId == snapshot.MapId &&
                !r.Members.Any(m => own.Members.Any(o => SameIdentity(m, o)))).OrderBy(r => r.GroupId))
                .Select((r, i) => new Bucket(r.GroupId, i + 1, r.GroupId == ownKey, r.Members)).ToArray();
        }
        var assignments = new Dictionary<uint, Bucket>();
        foreach (var player in snapshot.Combatants.Where(c => !c.IsUnknownSummons)) {
            var matches = candidates.Where(r => r.Members.Any(m => Matches(m, player))).ToArray();
            // Ambiguous names/overlapping records are not a reason to guess a party.
            if (matches.Length != 1) continue;
            var roster = matches[0];
            if (roster.Members.Count(m => Matches(m, player)) != 1) continue;
            assignments[player.ActorId] = roster;
        }
        return candidates.Select(r => new RaidParty(r.Key, r.IsOwn,
            assignments.Where(a => a.Value == r).Select(a => a.Key).ToArray(), r.Number))
            .Where(p => p.Actors.Count > 0).ToArray();
    }

    private static bool Valid(PartyRosterEvent r) => r.Complete && r.GroupId != 0 && (r.Capacity is >= 1 and <= 5 or 10) &&
        r.Members.Count > 0 && r.Members.Count <= r.Capacity &&
        r.Members.All(m => m.ServerId > 0 && !string.IsNullOrWhiteSpace(m.Name) && m.Slot >= 1 && m.Slot <= r.Capacity) &&
        r.Members.Select(m => m.Slot).Distinct().Count() == r.Members.Count &&
        r.Members.Select(m => (m.Name.Trim().ToUpperInvariant(), m.ServerId)).Distinct().Count() == r.Members.Count;

    private static bool Matches(PartyMemberInfo m, CombatantSnapshot p) =>
        string.Equals(m.Name.Trim(), p.Name.Trim(), StringComparison.OrdinalIgnoreCase) && (p.ServerId == 0 || p.ServerId == m.ServerId);
    private static bool SameIdentity(PartyMemberInfo a, PartyMemberInfo b) => a.ServerId == b.ServerId &&
        string.Equals(a.Name.Trim(), b.Name.Trim(), StringComparison.OrdinalIgnoreCase);
}
