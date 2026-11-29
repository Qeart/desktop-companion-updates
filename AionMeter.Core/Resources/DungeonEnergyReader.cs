using System.Buffers.Binary;
using AionMeter.Core.Events;
using AionMeter.Core.Protocol;

namespace AionMeter.Core.Resources;

/// <summary>Odyle entry 60000001 in the server's 0B61 list and 0C61 changes. No OCR or inferred recharge.</summary>
public static class DungeonEnergyReader
{
    private const uint EnergyId = 60_000_001;

    public static DungeonEnergyEvent? Read(ushort opcode, ReadOnlySpan<byte> body, long at)
    {
        if (opcode is not (Opcodes.ContentEntries or Opcodes.ContentEntryUpdate)) return null;
        var whole = opcode == Opcodes.ContentEntries;
        if (body.Length > 65_536) return whole ? new(at, null, null, true) : null;
        if (!whole) {
            if (body.IsEmpty) return null;
            var offset = 1;
            if (!Entries(body, ref offset, Math.Max(1, (int)body[0]), out var basic, out var charged) ||
                body.Length - offset > 5 || basic is null) return null;
            return new(at, basic, charged);
        }
        var energyHeaders = 0;
        for (var i = 0; i + 5 <= body.Length; i++)
            if (body[i] is 0 or 1 or 3 or 4 or 8 or 12 && BinaryPrimitives.ReadUInt32LittleEndian(body[(i + 1)..]) == EnergyId)
                energyHeaders++;
        if (energyHeaders != 1) return new(at, null, null, true);
        // Login records can prefix the list. Accept only a complete, bounded list ending at the record boundary.
        for (var start = 0; start < body.Length; start++) {
            var offset = start;
            if (!Number(body, ref offset, 1024, out var count) || count == 0) continue;
            if (Entries(body, ref offset, (int)count, out var basic, out var charged) && offset == body.Length && basic != null)
                return new(at, basic, charged, true);
        }
        // A new full list invalidates the preceding character's value even when its layout no longer reads.
        return new(at, null, null, true);
    }

    private static bool Entries(ReadOnlySpan<byte> body, ref int offset, int count, out uint? basic, out uint? charged)
    {
        basic = charged = null;
        for (var i = 0; i < count; i++) {
            if (offset < 0 || body.Length - offset < 5) return false;
            var kind = body[offset++];
            var id = BinaryPrimitives.ReadUInt32LittleEndian(body[offset..]); offset += 4;
            if (id is 0 or > 99_999_999) return false;
            if (kind is 1 or 3) {
                var size = kind == 1 ? 8 : 16;
                if (id == EnergyId || body.Length - offset < size) return false;
                offset += size; continue;
            }
            uint first = 0, second = 0;
            if (kind is not (0 or 4 or 8 or 12)) return false;
            if ((kind & 4) != 0 && !Number(body, ref offset, 1_000_000, out first)) return false;
            if ((kind & 8) != 0 && !Number(body, ref offset, 1_000_000, out second)) return false;
            if (id != EnergyId) continue;
            if (basic != null || first > 100_000 || second > 100_000) return false;
            basic = first; charged = second;
        }
        return true;
    }

    private static bool Number(ReadOnlySpan<byte> bytes, ref int offset, uint maximum, out uint value)
    {
        var start = offset;
        if (!Wire.TryVarint(bytes, ref offset, out value) || value > maximum) return false;
        return offset - start < 5 || bytes[offset - 1] <= 0x0F;
    }
}
