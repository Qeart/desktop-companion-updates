using System.Text.Json;
using AionMeter.Core;
using AionMeter.Core.Combat;
using AionMeter.Core.Events;
using AionMeter.Core.Game;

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
    [Theory]
    [InlineData(0)] [InlineData(10)] [InlineData(12)]
    public void A_flat_force_roster_or_missing_capacity_does_not_establish_parties(int capacity)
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
        Assert.Empty(RaidPartyLayout.Read(Snapshot(own,own with {TimeMs=600,Capacity=10})));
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
}
