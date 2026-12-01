using System.Text.Json;
using System.Text;
using AionMeter.Core;
using AionMeter.Core.Combat;
using AionMeter.Core.Events;
using AionMeter.Core.Game;
using AionMeter.Core.Protocol;

namespace Aurum.Tests;

public class RaidPartyLayoutTests
{
    private static PartyMemberInfo Member(string name, int slot, int server = 2305) => new(name, server, 45, 0, 100000, GameClass.Chanter, slot);
    private static PartyRosterEvent Party(uint key, int map, params string[] names) => new(500,
        names.Select((n, i) => Member(n, i + 1)).ToArray(), key, true, 5, map);
    private static CombatantSnapshot Player(uint id, string name, bool self = false, int server = 2305) =>
        new(id, name, GameClass.Chanter, self, 1000, 100, .1, 1, 0, 1000, 0, server);
    private static EncounterSnapshot Snapshot(params PartyRosterEvent[] rosters) => new(Guid.NewGuid(), "Raid", "Instance",
        DateTimeOffset.UnixEpoch, 10000, 10000, true, default, 10000, 1000, null,
        [Player(1,"Self",true), Player(2,"Ally"), Player(3,"OtherA"), Player(4,"OtherB")])
        { MapId = 600081, OwnPartyKey = 55, PartyRosters = rosters };

    [Fact]
    public void Separate_confirmed_rosters_group_by_membership_and_not_damage_rank()
    {
        var s = Snapshot(Party(55,600081,"Self","Ally"),Party(99,600081,"OtherA","OtherB"));
        var groups = RaidPartyLayout.Read(s with { Combatants = s.Combatants.Reverse().ToArray() });
        Assert.Equal(2, groups.Count); Assert.True(groups[0].IsOwn);
        Assert.Equal(new uint[]{1,2}, groups[0].Actors.Order());
        Assert.Equal(new uint[]{3,4}, groups[1].Actors.Order());
    }
    [Fact]
    public void Confirmed_membership_does_not_require_the_owner_to_deal_damage()
    {
        var s = Snapshot(Party(55,600081,"Self","Ally"),Party(99,600081,"OtherA","OtherB"));
        var groups = RaidPartyLayout.Read(s with { Combatants = s.Combatants.Where(p => !p.IsSelf).ToArray() });
        Assert.Equal(2, groups.Count);
        Assert.True(groups[0].IsOwn);
        Assert.Equal(new uint[]{2}, groups[0].Actors);
        Assert.Equal(new uint[]{3,4}, groups[1].Actors.Order());
    }
    [Theory]
    [InlineData(0)] [InlineData(12)]
    public void Unsupported_capacity_does_not_establish_parties(int capacity)
    {
        var roster=Party(55,600081,"Self","Ally","OtherA","OtherB") with { Capacity=capacity };
        Assert.Empty(RaidPartyLayout.Read(Snapshot(roster)));
    }
    [Fact]
    public void Older_history_and_missing_owner_stay_unknown()
    {
        Assert.Empty(RaidPartyLayout.Read(Snapshot()));
        Assert.Empty(RaidPartyLayout.Read(Snapshot(Party(55,600081,"Self","Ally")) with { OwnPartyKey=null }));
    }
    [Fact]
    public void Other_finder_instances_and_open_world_rosters_cannot_make_a_second_party()
    {
        var own=Party(55,600081,"Self","Ally");
        Assert.Single(RaidPartyLayout.Read(Snapshot(own,Party(99,600082,"OtherA","OtherB"))));
        Assert.Single(RaidPartyLayout.Read(Snapshot(own,Party(99,0,"OtherA","OtherB"))));
        Assert.Single(RaidPartyLayout.Read(Snapshot(own,Party(99,1110,"OtherA","OtherB")) with { MapId=1110 }));
    }
    [Theory]
    [InlineData(0)] [InlineData(6)]
    public void Missing_or_out_of_range_slots_do_not_make_a_party(int slot)
    {
        var r=Party(55,600081,"Self","Ally");
        Assert.Empty(RaidPartyLayout.Read(Snapshot(r with { Members=[r.Members[0] with {Slot=slot}, r.Members[1]] })));
    }
    [Fact]
    public void Incomplete_duplicate_and_overlapping_records_are_not_divided_into_fake_parties()
    {
        var own=Party(55,600081,"Self","Ally");
        Assert.Empty(RaidPartyLayout.Read(Snapshot(own with {Complete=false})));
        Assert.Empty(RaidPartyLayout.Read(Snapshot(own with {Members=[own.Members[0],own.Members[1] with {Slot=1}]})));
        Assert.Single(RaidPartyLayout.Read(Snapshot(own,Party(99,600081,"Ally","OtherA"))));
        Assert.Empty(RaidPartyLayout.Read(Snapshot(own,own with {TimeMs=600,Capacity=12})));
    }
    [Fact]
    public void A_known_other_server_is_rejected_and_ambiguous_names_without_servers_stay_unknown()
    {
        var s=Snapshot(Party(55,600081,"Self","Ally"),Party(99,600081,"OtherA","OtherB"));
        s=s with {Combatants=[Player(1,"Self",true), Player(2,"Ally",server:2306), Player(3,"OtherA")]};
        Assert.DoesNotContain(RaidPartyLayout.Read(s).SelectMany(p=>p.Actors),id=>id==2);
        var own=Party(55,600081,"Self","Ally");
        var other=Party(99,600081,"Ally") with {Members=[Member("Ally",1,2306)]};
        s=Snapshot(own,other) with {Combatants=[Player(1,"Self",true),Player(2,"Ally",server:0)]};
        Assert.DoesNotContain(RaidPartyLayout.Read(s).SelectMany(p=>p.Actors),id=>id==2);
    }
    [Fact]
    public void History_roundtrip_keeps_membership_separate_from_ranking()
    {
        var s=Snapshot(Party(55,600081,"Self","Ally"),Party(99,600081,"OtherA","OtherB"));
        var copy=JsonSerializer.Deserialize<EncounterSnapshot>(JsonSerializer.Serialize(s))!;
        Assert.Equal(2,RaidPartyLayout.Read(copy).Count);
        Assert.Equal(5,copy.PartyRosters[0].Capacity); Assert.Equal(2,copy.PartyRosters[0].Members[1].Slot);
    }
    [Fact]
    public void Roster_before_identity_is_retained_and_finished_history_does_not_use_a_future_party()
    {
        var tracker=new CombatTracker(GameData.Empty,new MeterOptions {GroupOnly=true,MinSavedFightMs=0});
        tracker.Process(Party(55,600081,"Self","Ally"));
        tracker.Process(new SelfIdentifiedEvent(600,1,"Self",2305,GameClass.Chanter));
        tracker.Process(new ZoneChangedEvent(700,600081,"Instance",true));
        tracker.Process(new PlayerSeenEvent(800,2,"Ally",2305,GameClass.Chanter));
        tracker.Process(new DamageEvent(1000,1,500,11020000,1000,HitFlags.None));
        tracker.Process(new DamageEvent(2000,2,500,11020000,1000,HitFlags.None));
        var before=tracker.Record(null)!;
        Assert.Single(RaidPartyLayout.Read(before.Summary));
        tracker.Process(Party(77,600081,"Self","NewAlly") with {TimeMs=3000});
        Assert.Equal(55u,before.Summary.OwnPartyKey); Assert.Equal(2,Assert.Single(RaidPartyLayout.Read(before.Summary)).Actors.Count);
        Assert.Equal(2,before.Version);
    }
    [Fact]
    public void Own_party_evidence_crosses_map_loading_only_after_owner_is_reconfirmed()
    {
        var tracker=new CombatTracker(GameData.Empty,new MeterOptions {GroupOnly=true,MinSavedFightMs=0});
        tracker.Process(new SelfIdentifiedEvent(100,1,"Self",2305,GameClass.Chanter));
        tracker.Process(Party(55,0,"Self","Ally"));
        tracker.Process(new LocalIdentityLostEvent(600,true));
        tracker.Process(new ZoneChangedEvent(700,600081,"Instance",true));
        tracker.Process(new SelfIdentifiedEvent(800,10,"Self",2305,GameClass.Chanter));
        tracker.Process(new PlayerSeenEvent(900,20,"Ally",2305,GameClass.Chanter));
        tracker.Process(new DamageEvent(1000,10,500,11020000,1000,HitFlags.None));
        tracker.Process(new DamageEvent(2000,20,500,11020000,1000,HitFlags.None));
        Assert.Equal(new uint[]{10,20},Assert.Single(RaidPartyLayout.Read(tracker.Record(null)!.Summary)).Actors.Order());
    }
    [Fact]
    public void A_pending_roster_survives_the_zone_record_before_the_first_self_record()
    {
        var tracker=new CombatTracker(GameData.Empty,new MeterOptions {GroupOnly=true,MinSavedFightMs=0});
        tracker.Process(Party(55,600081,"Self","Ally"));
        tracker.Process(new ZoneChangedEvent(600,600081,"Instance",true));
        tracker.Process(new SelfIdentifiedEvent(700,1,"Self",2305,GameClass.Chanter));
        tracker.Process(new PlayerSeenEvent(800,2,"Ally",2305,GameClass.Chanter));
        tracker.Process(new DamageEvent(1000,1,500,11020000,1000,HitFlags.None));
        tracker.Process(new DamageEvent(2000,2,500,11020000,1000,HitFlags.None));
        Assert.Equal(2,Assert.Single(RaidPartyLayout.Read(tracker.Record(null)!.Summary)).Actors.Count);
    }

    private static PartyRosterEvent Force(params PartyMemberInfo[] members) => new(500,
        members, 55, true, 10, 600081);
    private static EncounterSnapshot ForceFight() => Snapshot(Force(
        Enumerable.Range(1,10).Select(i => Member(i == 9 ? "Self" : "Member"+i, i)).ToArray())) with {
        Combatants = Enumerable.Range(1,10).Select(i => Player((uint)i, i == 9 ? "Self" : "Member"+i, i == 9)).ToArray()
    };

    [Fact]
    public void Ten_slot_force_keeps_wire_parties_when_damage_ranking_changes()
    {
        var s = ForceFight();
        foreach (var players in new[] { s.Combatants, s.Combatants.Reverse().ToArray() }) {
            var groups = RaidPartyLayout.Read(s with { Combatants = players });
            Assert.Equal(new[]{1,2}, groups.Select(p => p.Number));
            Assert.False(groups[0].IsOwn); Assert.True(groups[1].IsOwn);
            Assert.Equal(Enumerable.Range(1,5).Select(i=>(uint)i), groups[0].Actors.Order());
            Assert.Equal(Enumerable.Range(6,5).Select(i=>(uint)i), groups[1].Actors.Order());
            Assert.Equal(groups[0].Key, groups[1].Key);
        }
    }

    [Fact]
    public void Fewer_active_players_and_no_owner_row_still_have_their_original_parties()
    {
        var s = ForceFight();
        var groups = RaidPartyLayout.Read(s with { Combatants = s.Combatants.Where(p => p.ActorId is 2 or 4 or 6).ToArray() });
        Assert.Equal(new[]{1,2}, groups.Select(p => p.Number));
        Assert.Equal(new uint[]{2,4}, groups[0].Actors);
        Assert.Equal(new uint[]{6}, groups[1].Actors);
        Assert.DoesNotContain(groups, p => p.IsOwn);
    }

    [Fact]
    public void Vacant_force_slots_do_not_shift_the_party_boundary()
    {
        var s = ForceFight();
        s = s with { PartyRosters = [s.PartyRosters[0] with {
            Members = s.PartyRosters[0].Members.Where(m => m.Slot is 2 or 5 or 6 or 9).ToArray()
        }] };
        var groups = RaidPartyLayout.Read(s);
        Assert.Equal(new uint[]{2,5}, groups[0].Actors);
        Assert.Equal(new uint[]{6,9}, groups[1].Actors);
        var secondOnly = RaidPartyLayout.Read(s with { Combatants = [s.Combatants[5]] });
        Assert.Equal(2, Assert.Single(secondOnly).Number);
    }

    [Theory]
    [InlineData(0)] [InlineData(1110)] [InlineData(600082)]
    public void A_force_roster_from_another_map_or_open_world_is_not_assumed_current(int rosterMap)
    {
        var s = ForceFight();
        Assert.Empty(RaidPartyLayout.Read(s with { PartyRosters = [s.PartyRosters[0] with { MapId=rosterMap }] }));
        Assert.Empty(RaidPartyLayout.Read(s with { MapId=1110, PartyRosters=[s.PartyRosters[0] with {MapId=1110}] }));
    }

    [Fact]
    public void Incomplete_force_rosters_and_bad_slots_are_rejected()
    {
        var s = ForceFight(); var r = s.PartyRosters[0];
        Assert.Empty(RaidPartyLayout.Read(s with { PartyRosters=[r with { Complete=false }] }));
        foreach (var slot in new[]{0,2,11})
            Assert.Empty(RaidPartyLayout.Read(s with { PartyRosters=[r with {
                Members=r.Members.Select(m=>m.Slot==1 ? m with {Slot=slot} : m).ToArray()
            }] }));
    }

    [Fact]
    public void Same_names_on_different_servers_do_not_cross_force_parties()
    {
        var r = Force(Member("Twin",1), Member("Twin",6,2306), Member("Self",9));
        var s = Snapshot(r) with { Combatants=[Player(1,"Self",true), Player(2,"Twin",server:2306),Player(3,"Twin",server:0)] };
        var groups = RaidPartyLayout.Read(s);
        Assert.Equal(2, Assert.Single(groups).Number);
        Assert.Equal(new uint[]{1,2}, groups[0].Actors.Order());
    }

    [Fact]
    public void History_retains_the_original_force_slots_after_a_later_party_move()
    {
        var s = ForceFight();
        var history = JsonSerializer.Deserialize<EncounterSnapshot>(JsonSerializer.Serialize(s))!;
        var changed = s.PartyRosters[0] with { TimeMs=600, Members=s.PartyRosters[0].Members.Select(m =>
            m.Slot==2 ? m with { Slot=6 } : m.Slot==6 ? m with { Slot=2 } : m).ToArray() };
        var live = RaidPartyLayout.Read(s with { PartyRosters=[s.PartyRosters[0],changed] });
        Assert.Contains(6u, live[0].Actors); Assert.Contains(2u, live[1].Actors);
        Assert.Contains(2u, RaidPartyLayout.Read(history)[0].Actors);
        Assert.Contains(6u, RaidPartyLayout.Read(history)[1].Actors);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Wire_force_roster_reaches_columns_with_original_slots_even_without_owner_damage(bool vacancies)
    {
        // Synthetic wire variant: ten positions, variable member tails and vacancies.
        // No real names, IDs or captured packets are included in this fixture.
        var b = new List<byte>(BitConverter.GetBytes(55u));
        b.Add(0); b.Add(10); b.AddRange(BitConverter.GetBytes(600081u));
        b.AddRange(new byte[13]); b.Add(10);
        for (byte slot=1;slot<=10;slot++) {
            if (vacancies && slot is 1 or 3 or 8 or 10) {
                b.AddRange(new byte[]{0,slot}); b.AddRange(new byte[9]); continue;
            }
            var name = slot==9 ? "Self" : "Member"+slot;
            b.AddRange(new byte[]{0x1E,slot});
            b.AddRange(BitConverter.GetBytes((2305UL<<48) | slot));
            b.Add((byte)Encoding.UTF8.GetByteCount(name)); b.AddRange(Encoding.UTF8.GetBytes(name));
            b.AddRange(BitConverter.GetBytes(36u)); b.AddRange(BitConverter.GetBytes(45u)); b.AddRange(BitConverter.GetBytes(3000u));
            if (slot==4) b.Add(0xFF);
            b.AddRange(BitConverter.GetBytes((ushort)2305)); b.AddRange(BitConverter.GetBytes((ushort)4333)); b.Add(3);
            b.AddRange(BitConverter.GetBytes(190000UL)); b.AddRange(new byte[]{1,2,1,0,0,0,42,1,0,0,0});
        }
        var events = new List<GameEvent>();
        new PacketParser(GameData.Empty, events.Add).Handle(Opcodes.PartyRoster,b.ToArray());
        var roster = Assert.IsType<PartyRosterEvent>(Assert.Single(events));
        Assert.True(roster.Complete); Assert.Equal(10,roster.Capacity);
        Assert.Equal(vacancies ? new[]{2,4,5,6,7,9} : Enumerable.Range(1,10),roster.Members.Select(m=>m.Slot));
        var tracker = new CombatTracker(GameData.Empty,new MeterOptions {GroupOnly=true,MinSavedFightMs=0});
        tracker.Process(new SelfIdentifiedEvent(100,9,"Self",2305,GameClass.Chanter));
        tracker.Process(new ZoneChangedEvent(200,600081,"Instance",true)); tracker.Process(roster);
        foreach (var id in new uint[]{2,4,6}) {
            tracker.Process(new PlayerSeenEvent(500,id,"Member"+id,2305,GameClass.Chanter));
            tracker.Process(new DamageEvent(1000+id,id,500,11020000,1000,HitFlags.None));
        }
        var history = JsonSerializer.Deserialize<FightRecord>(JsonSerializer.Serialize(tracker.Record(null)!))!;
        var groups = RaidPartyLayout.Read(history.Summary);
        Assert.Equal(new[]{1,2},groups.Select(p=>p.Number));
        Assert.Equal(new uint[]{2,4},groups[0].Actors.Order()); Assert.Equal(new uint[]{6},groups[1].Actors);
        Assert.DoesNotContain(history.Summary.Combatants,p=>p.IsSelf);
    }
}
