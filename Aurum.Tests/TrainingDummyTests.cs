using AionMeter.Core;
using AionMeter.Core.Combat;
using AionMeter.Core.Events;
using AionMeter.Core.Game;

namespace Aurum.Tests;

public class TrainingDummyTests
{
    private const uint Self=100, Dummy=500;
    private const int DummyCode=2400035;
    private static CombatTracker Tracker(bool isDummy=true, TargetMode mode=TargetMode.All)
    {
        var data=GameData.Empty;
        data.Npcs[DummyCode]=new(DummyCode,"Melee Training Scarecrow",true,isDummy);
        data.Npcs[2000002]=new(2000002,"Fixture Mob",false,false);
        var tracker=new CombatTracker(data,new MeterOptions {GroupOnly=true,TargetMode=mode,MinSavedFightMs=0});
        tracker.Process(new SelfIdentifiedEvent(100,Self,"Self",2305,GameClass.Templar));
        tracker.Process(new NpcSeenEvent(200,Dummy,DummyCode,10000));
        return tracker;
    }
    private static void Hit(CombatTracker t,long at,uint target=Dummy,long amount=1000,HitFlags flags=HitFlags.None) =>
        t.Process(new DamageEvent(at,Self,target,12020000,amount,flags));

    [Theory]
    [InlineData(TargetMode.All)] [InlineData(TargetMode.BossOnly)]
    public void Repeated_one_hit_dummy_deaths_remain_one_training_session(TargetMode mode)
    {
        var t=Tracker(mode:mode); Guid? id=null; var saved=new List<FightRecord>(); t.EncounterFinished+=saved.Add;
        for(var i=1;i<=6;i++) {
            var at=i*1000L;
            t.Process(new NpcHpEvent(at-1,Dummy,10000,10000)); Hit(t,at);
            id??=t.Snapshot(null,at)!.Id;
            t.Process(new NpcHpEvent(at+1,Dummy,0,10000));
            t.Process(new DeathEvent(at+2,Dummy)); t.Process(new BattleStateEvent(at+3,Dummy,false));
            var current=t.Snapshot(null,at+3)!;
            Assert.True(current.IsActive); Assert.Equal(id,current.Id); Assert.Equal(i*1000,current.TotalDamage);
            Assert.Null(current.KillEstimate); Assert.Empty(saved);
        }
        var training=t.Record(null)!;
        Assert.Equal(5000,training.Summary.CombatMs); Assert.Equal(1200,training.Summary.PartyDps);
        t.Reset(); Assert.Single(saved); Assert.Equal(6000,saved[0].Summary.TotalDamage);
        Assert.Equal(EncounterEndReason.Manual,saved[0].Summary.Reason);
    }
    [Fact]
    public void Regenerating_dummy_HP_does_not_count_as_a_wipe()
    {
        var t=Tracker(); Hit(t,1000); var id=t.Snapshot(null,1000)!.Id;
        t.Process(new NpcHpEvent(1100,Dummy,5000,10000));
        t.Process(new NpcHpEvent(1500,Dummy,10000,10000)); Hit(t,2000);
        Assert.Equal(id,t.Snapshot(null,2000)!.Id); Assert.True(t.Snapshot(null,2000)!.IsActive);
        Assert.Equal(2000,t.Snapshot(null,2000)!.TotalDamage);
    }
    [Fact]
    public void Combat_exit_notifications_do_not_end_training()
    {
        var t=Tracker(); Hit(t,1000); var id=t.Snapshot(null,1000)!.Id;
        t.Process(new BattleStateEvent(1100,Dummy,false)); Hit(t,2000);
        Assert.Equal(id,t.Snapshot(null,2000)!.Id); Assert.Equal(2000,t.Snapshot(null,2000)!.TotalDamage);
    }
    [Fact]
    public void Hits_and_dots_still_count_when_the_training_target_reports_zero_HP()
    {
        var t=Tracker(); Hit(t,1000); var id=t.Snapshot(null,1000)!.Id;
        t.Process(new DeathEvent(1100,Dummy)); Hit(t,2000); Hit(t,3000,amount:500,flags:HitFlags.Dot);
        Assert.Equal(id,t.Snapshot(null,3000)!.Id); Assert.Equal(2500,t.Snapshot(null,3000)!.TotalDamage);
        Assert.Contains(t.ExportCache().Npcs,n=>n.Id==Dummy&&n.Code==DummyCode);
    }
    [Fact]
    public void A_respawned_dummy_actor_keeps_the_original_clock_and_damage()
    {
        var t=Tracker(); Hit(t,1000); var id=t.Snapshot(null,1000)!.Id;
        t.Process(new DeathEvent(1100,Dummy)); t.Process(new NpcSeenEvent(1500,501,DummyCode,10000));
        Hit(t,2000,501); Hit(t,4000,501);
        var current=t.Snapshot(null,4000)!;
        Assert.Equal(id,current.Id); Assert.Equal(3000,current.TotalDamage); Assert.Equal(3000,current.CombatMs);
    }
    [Fact]
    public void Training_ends_after_a_long_damage_pause_even_when_dummy_HP_is_zero()
    {
        var t=Tracker(); Hit(t,1000); t.Process(new DeathEvent(1100,Dummy));
        t.Tick(15000); Assert.True(t.Snapshot(null,15000)!.IsActive);
        t.Tick(31001); Assert.False(t.Snapshot(null,31001)!.IsActive);
        Assert.Equal(EncounterEndReason.Idle,t.Snapshot(null,31001)!.Reason);
        Hit(t,32000); Assert.True(t.Snapshot(null,32000)!.IsActive); Assert.Equal(1000,t.Snapshot(null,32000)!.TotalDamage);
    }
    [Fact]
    public void Moving_from_a_dummy_to_a_normal_enemy_starts_a_separate_fight()
    {
        var t=Tracker(); Hit(t,1000); var id=t.Snapshot(null,1000)!.Id;
        t.Process(new NpcSeenEvent(1500,501,2000002,10000)); Hit(t,2000,501,250);
        var current=t.Snapshot(null,2000)!;
        Assert.NotEqual(id,current.Id); Assert.Equal(250,current.TotalDamage);
    }
    [Fact]
    public void An_ordinary_boss_with_a_training_name_still_ends_on_death()
    {
        var t=Tracker(isDummy:false); Hit(t,1000); t.Process(new DeathEvent(1100,Dummy));
        Assert.False(t.Snapshot(null,1100)!.IsActive); Assert.Equal(EncounterEndReason.Kill,t.Snapshot(null,1100)!.Reason);
        Hit(t,1200,amount:500,flags:HitFlags.Dot); Assert.Equal(1000,t.Snapshot(null,1200)!.TotalDamage);
        Assert.DoesNotContain(t.ExportCache().Npcs,n=>n.Id==Dummy);
    }
    [Fact]
    public void Healing_and_other_party_members_remain_in_the_same_training_session()
    {
        var t=Tracker();
        t.Process(new PartyRosterEvent(300,[new("Self",2305,45,0,0,GameClass.Templar),new("Ally",2305,45,0,0,GameClass.Cleric)],55));
        t.Process(new PlayerSeenEvent(400,101,"Ally",2305,GameClass.Cleric));
        Hit(t,1000); t.Process(new DeathEvent(1100,Dummy));
        t.Process(new HealEvent(1200,101,Self,17010000,500,HitFlags.None));
        t.Process(new DamageEvent(2000,101,Dummy,17010000,3000,HitFlags.None));
        var current=t.Snapshot(null,2000)!;
        Assert.True(current.IsActive); Assert.Equal(2,current.Combatants.Count);
        Assert.Equal(4000,current.TotalDamage); Assert.Equal(500,current.TotalHealing);
    }
}
