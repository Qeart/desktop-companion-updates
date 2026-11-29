using AionMeter.Core;
using AionMeter.Core.Events;
using AionMeter.Core.Game;
using AionMeter.Core.Protocol;
using AionMeter.Core.Resources;

namespace Aurum.Tests;

public sealed class DungeonEnergyTests
{
    private static DungeonEnergyEvent? Update(string body) => DungeonEnergyReader.Read(Opcodes.ContentEntryUpdate, Convert.FromHexString(body), 1000);
    private static SelfIdentifiedEvent Self(long at = 100, string name = "Self", uint actor = 100, int server = 2305) => new(at, actor, name, server, GameClass.Chanter);
    private static byte[] Entry(byte kind, uint id, params uint[] values)
    {
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        writer.Write(kind); writer.Write(id);
        foreach (var number in values) {
            var value = number;
            do { writer.Write((byte)((value & 127) | (value > 127 ? 128u : 0))); value >>= 7; } while (value > 0);
        }
        return stream.ToArray();
    }

    [Fact]
    public void Named_character_with_missing_server_keeps_energy_when_actor_changes_on_map_exit()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self(100, "Self", 100, 0));
        tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(new LocalIdentityLostEvent(300, IsZoneChange: true));
        tracker.Process(Self(400, "Self", 101, 0));
        Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Later_confirmed_server_and_new_actor_do_not_turn_the_same_name_into_another_character()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self(100, "Self", 100, 0));
        tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(new LocalIdentityLostEvent(300, IsZoneChange: true));
        tracker.Process(Self(400, "Self", 101, 2305));
        Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Transient_different_identity_cannot_permanently_delete_a_confirmed_resource()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self());
        tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(Self(300, "Other", 101)); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(Self(400)); Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Theory]
    [InlineData("010C018793031EF0060128000000", 30u, 880u)]
    [InlineData("000801879303AB0E03", 0u, 1835u)]
    [InlineData("010401879303C806", 840u, 0u)]
    [InlineData("010001879303", 0u, 0u)]
    public void Documented_change_masks_read_both_parts_including_zero(string body, uint basic, uint charged)
    {
        var value = Assert.IsType<DungeonEnergyEvent>(Update(body));
        Assert.Equal(basic, value.Basic); Assert.Equal(charged, value.Charged); Assert.False(value.FullList);
    }

    [Theory]
    [InlineData("")]
    [InlineData("00000987930303")]
    [InlineData("000C01000000040103")]
    [InlineData("010C018793031E")]
    [InlineData("010C018793031E80")]
    [InlineData("010C018793031EF006000000000000")]
    [InlineData("010401879303FFFFFFFF1F")]
    [InlineData("010401879303A18D06")]
    public void Unrelated_malformed_oversized_updates_cannot_clear_or_invent_energy(string body) => Assert.Null(Update(body));

    [Fact]
    public void Full_list_reads_time_entries_prefix_and_bounded_target()
    {
        var body = new byte[] { 255, 255, 2, 3 }.Concat(Entry(3, 3)).Concat(new byte[16])
            .Concat(Entry(12, 60_000_001, 120, 1130)).Concat(Entry(4, 4, 6)).ToArray();
        var energy = Assert.IsType<DungeonEnergyEvent>(DungeonEnergyReader.Read(Opcodes.ContentEntries, body, 1000));
        Assert.Equal(120u, energy.Basic); Assert.Equal(1130u, energy.Charged); Assert.True(energy.FullList);
    }

    [Fact]
    public void Public_reference_login_with_two_u64_fields_matches_its_documented_energy()
    {
        // Public resource-list fixture from A2Tools-DPS-Meter's 2026-10-29 regression test; no identities or combat capture.
        var packet = Convert.FromHexString(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","odyle-login-2026-10-29.hex")));
        var offset = 0; Assert.True(Wire.TryVarint(packet, ref offset, out _));
        Assert.Equal(Opcodes.ContentEntries, Opcodes.Of(packet[offset], packet[offset + 1]));
        var energy = DungeonEnergyReader.Read(Opcodes.ContentEntries, packet.AsSpan(offset + 2), 1000)!;
        Assert.Equal(120u, energy.Basic); Assert.Equal(1130u, energy.Charged);
    }

    [Fact]
    public void Full_list_without_readable_energy_explicitly_invalidates_previous_state()
    {
        var energy = Assert.IsType<DungeonEnergyEvent>(DungeonEnergyReader.Read(Opcodes.ContentEntries, [1, 4, 1, 0, 0, 0, 3], 1000));
        Assert.Null(energy.Basic); Assert.True(energy.FullList);
    }

    [Fact]
    public void Duplicate_energy_entries_in_one_full_list_are_ambiguous()
    {
        var body = new byte[] { 2 }.Concat(Entry(12, 60_000_001, 1, 2)).Concat(Entry(12, 60_000_001, 3, 4)).ToArray();
        Assert.Null(DungeonEnergyReader.Read(Opcodes.ContentEntries, body, 1000)!.Basic);
    }

    [Fact]
    public void Server_pipeline_delivers_energy_without_combat_identity_inference()
    {
        var tracker = new DungeonEnergyTracker(); var resolver = new LocalPlayerResolver();
        void Server(GameEvent ev) { tracker.Process(ev); resolver.Process(ev); }
        var parser = new PacketParser(GameData.Empty, Server) { TimeMs = 200 };
        Server(Self());
        parser.Handle(Opcodes.ContentEntryUpdate, Convert.FromHexString("010C018793031EF0060128000000"));
        Assert.Equal(910u, tracker.Snapshot().Total);
        resolver.Process(new LocalIdentityLostEvent(300));
        resolver.Process(Self(400, "Other", 101));
        Assert.Equal(910u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Confirmed_value_is_retained_until_server_changes_it_not_predicted()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self());
        tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(new CastEvent(1000000, 100, 500, 18010000));
        Assert.Equal(870u, tracker.Snapshot().Total); Assert.Equal(200, tracker.Snapshot().Timestamp);
        tracker.Process(new DungeonEnergyEvent(1000010, 15, 840)); Assert.Equal(855u, tracker.Snapshot().Total);
        tracker.Process(new DungeonEnergyEvent(190, 99, 99)); Assert.Equal(855u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Pending_login_energy_before_map_and_identity_binds_to_new_character()
    {
        var tracker = new DungeonEnergyTracker();
        tracker.Process(new DungeonEnergyEvent(100, 30, 840, true)); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(new LocalIdentityLostEvent(200, IsZoneChange: true)); tracker.Process(Self(8000));
        Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Same_character_map_transition_retains_confirmed_energy_without_another_resource_packet()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(new LocalIdentityLostEvent(300, IsZoneChange: true)); Assert.Equal(870u, tracker.Snapshot().Total);
        tracker.Process(Self(400, actor: 101)); Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Different_character_cannot_inherit_a_previous_characters_energy()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840, true));
        tracker.Process(Self(300)); // Confirm whose full login list it was before switching again.
        tracker.Process(new LocalIdentityLostEvent(5000, IsZoneChange: true)); tracker.Process(Self(6000, "Alt", 101));
        Assert.Null(tracker.Snapshot().Total);
    }

    [Fact]
    public void Login_resource_survives_a_later_map_notification_during_loading()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self());
        tracker.Process(new LocalIdentityLostEvent(200, IsZoneChange: true));
        tracker.Process(new DungeonEnergyEvent(1000, 0, 655, true));
        tracker.Process(new LocalIdentityLostEvent(4500, IsZoneChange: true));
        tracker.Process(Self(8000)); Assert.Equal(655u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Login_resource_survives_actor_rebinding_and_is_confirmed_as_zero_plus_655()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self());
        tracker.Process(new LocalIdentityLostEvent(200, IsZoneChange: true));
        tracker.Process(new DungeonEnergyEvent(1000, 0, 655, true));
        tracker.Process(new LocalIdentityLostEvent(4500));
        tracker.Process(Self(8000, actor: 101));
        Assert.Equal(0u, tracker.Snapshot().Basic); Assert.Equal(655u, tracker.Snapshot().Charged);
    }

    [Fact]
    public void Unreadable_full_list_and_disconnect_clear_data_but_loading_time_does_not_expire_a_resource_list()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(new DungeonEnergyEvent(300, null, null, true)); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(Self(350));
        tracker.Process(new DungeonEnergyEvent(400, 0, 0)); Assert.Equal(0u, tracker.Snapshot().Total);
        tracker.Reset(); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(new DungeonEnergyEvent(500, 30, 840, true)); tracker.Process(Self(40000));
        Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Older_identity_events_cannot_replace_a_newer_character()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self(1000)); tracker.Process(new DungeonEnergyEvent(1100, 30, 840));
        tracker.Process(Self(900, "Alt", 101)); tracker.Process(new LocalIdentityLostEvent(950));
        Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Naming_an_already_confirmed_local_actor_does_not_discard_energy()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self(100, "", 100, 0));
        tracker.Process(new DungeonEnergyEvent(200, 30, 840)); tracker.Process(Self(300));
        Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Rebinding_the_same_character_after_identity_invalidation_preserves_confirmed_resource()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(new LocalIdentityLostEvent(300)); Assert.Equal(870u, tracker.Snapshot().Total);
        tracker.Process(Self(400, actor: 101)); Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Same_name_on_a_different_confirmed_server_cannot_inherit_the_balance()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(Self(300, server: 2308)); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(Self(400)); Assert.Equal(870u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Full_list_replaces_the_old_owners_value_and_waits_for_the_server_self_record()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(new DungeonEnergyEvent(300, 15, 880, true)); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(Self(400, "Alt", 101, 2308)); Assert.Equal(895u, tracker.Snapshot().Total);
        tracker.Process(Self(500)); Assert.Null(tracker.Snapshot().Total);
    }

    [Fact]
    public void Unnamed_self_records_cannot_erase_a_named_balance_or_bind_a_new_login_list()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(Self(300, "", 101, 0)); Assert.Equal(870u, tracker.Snapshot().Total);
        tracker.Process(new DungeonEnergyEvent(400, 15, 880, true));
        tracker.Process(Self(500, "", 102, 0)); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(Self(600)); Assert.Equal(895u, tracker.Snapshot().Total);
    }

    [Fact]
    public void Repeated_map_exits_and_missing_server_metadata_do_not_expire_or_recreate_energy()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        for(var i = 1; i <= 20; i++) {
            tracker.Process(new LocalIdentityLostEvent(i * 60_000, IsZoneChange: true));
            tracker.Process(Self(i * 60_000 + 1, actor: (uint)(100 + i), server: i % 2 == 0 ? 2305 : 0));
            Assert.Equal(870u, tracker.Snapshot().Total); Assert.Equal(200, tracker.Snapshot().Timestamp);
        }
    }

    [Fact]
    public void Fresh_server_delta_can_confirm_the_current_character_while_older_updates_cannot()
    {
        var tracker = new DungeonEnergyTracker(); tracker.Process(Self()); tracker.Process(new DungeonEnergyEvent(200, 30, 840));
        tracker.Process(Self(300, "Alt", 101)); Assert.Null(tracker.Snapshot().Total);
        tracker.Process(new DungeonEnergyEvent(400, 15, 880)); Assert.Equal(895u, tracker.Snapshot().Total);
        tracker.Process(new DungeonEnergyEvent(150, 30, 840)); Assert.Equal(895u, tracker.Snapshot().Total);
    }
}
