using System.Text.Json;
using System.Text.RegularExpressions;
using AionMeter.Core.Events;

namespace AionMeter.Core.Pets;

public sealed record GenusSlotPool(int Slot, string[] Stats);
public sealed record GenusPool(string Genus, GenusSlotPool[] Slots);
public sealed record GenusStatChoice(int Slot, string[] Targets, string[] Alternatives, string Note = "");
public sealed record GenusBoardPlan(string Genus, GenusStatChoice[] Slots);
public sealed record GenusClassPlan(string Class, string Label, GenusBoardPlan[] Boards, string Note = "");
public sealed record GenusInsightData(int SchemaVersion, string ReviewedOn, string Mode, string[] Sources, GenusPool[] Pools, GenusClassPlan[] Classes);
public sealed record GenusInsightRow(int Slot, string? Stat, double Y);
public sealed record GenusInsightPanel(string Genus, IReadOnlyList<GenusInsightRow> Rows, double Pitch);
public sealed record GenusGoalRow(int Slot, string? Current, IReadOnlyList<string> Targets, bool Matches, bool Alternative, double Y, string Note);
public sealed record GenusInsightAdvice(string ClassLabel, string Genus, IReadOnlyList<GenusGoalRow> Rows, string Note);

public sealed class GenusInsightCatalog
{
    public static readonly string[] Genera = ["Cogni", "Fera", "Natura", "Varian", "Special"];
    private readonly GenusInsightData _data;
    private readonly string[] _stats;
    public string? Error { get; }
    public GenusInsightCatalog(GenusInsightData data)
    {
        _data = data; Error = Validate(data);
        _stats = Error == null ? data.Pools.SelectMany(p => p.Slots).SelectMany(s => s.Stats).Distinct().ToArray() : [];
    }
    public static GenusInsightCatalog Load(string file)
    {
        try { if (new FileInfo(file).Length > 1_000_000) throw new InvalidDataException("Oversized genus catalog"); return new(JsonSerializer.Deserialize<GenusInsightData>(File.ReadAllText(file), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidDataException("Empty genus catalog")); }
        catch (Exception e) when (e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
        { return new(new(0, "", "", [], [], [])); }
    }
    public static string Key(string value) => Regex.Replace(value.ToLowerInvariant(), "[^a-z]", "");
    public static string? Validate(GenusInsightData d)
    {
        if (d.SchemaVersion != 1 || d.Mode != "PvE DPS" || d.Pools is not { Length: 5 } || d.Classes is not { Length: 8 } || d.Sources is not { Length: > 0 }) return "Invalid genus catalog";
        if (d.Pools.Any(p => p == null) || d.Classes.Any(p => p == null)) return "Null genus/class";
        if (!d.Pools.Select(p => p.Genus).Order().SequenceEqual(Genera.Order()) || d.Classes.Select(p => p.Class).Distinct().Count() != 8) return "Invalid genera/classes";
        var supported = Enum.GetValues<GameClass>().Where(c => c is not GameClass.Unknown and not GameClass.Brawler).Select(c => c.ToString()).Order();
        if (!d.Classes.Select(c => c.Class).Order().SequenceEqual(supported)) return "Missing supported class";
        foreach (var pool in d.Pools)
            if (pool.Slots is not { Length: 9 } || pool.Slots.Any(s => s == null) || !pool.Slots.Select(s => s.Slot).Order().SequenceEqual(Enumerable.Range(1, 9)) || pool.Slots.Any(s => s.Stats is not { Length: > 0 } || s.Stats.Any(string.IsNullOrWhiteSpace))) return "Invalid slot pool";
        foreach (var profile in d.Classes) {
            if (!Enum.TryParse<GameClass>(profile.Class, out var cls) || cls == GameClass.Unknown || !Enum.IsDefined(cls) || cls.ToString() != profile.Class || profile.Boards is not { Length: 5 } || profile.Boards.Any(b => b == null) || !profile.Boards.Select(b => b.Genus).Order().SequenceEqual(Genera.Order())) return "Invalid class plan";
            foreach (var board in profile.Boards) {
                if (board.Slots is not { Length: 9 } || board.Slots.Any(s => s == null) || !board.Slots.Select(s => s.Slot).Order().SequenceEqual(Enumerable.Range(1, 9))) return "Incomplete genus plan";
                foreach (var goal in board.Slots) {
                    var legal = d.Pools.Single(p => p.Genus == board.Genus).Slots.Single(s => s.Slot == goal.Slot).Stats.Select(Key).ToHashSet();
                    if (goal.Targets is not { Length: > 0 and <= 4 } || goal.Alternatives == null || goal.Targets.Concat(goal.Alternatives).Any(s => string.IsNullOrWhiteSpace(s) || !legal.Contains(Key(s)))) return "Target outside slot pool";
                }
            }
        }
        return null;
    }
    public string? Recognize(string text, string genus, int slot)
    {
        if (Error != null || !Genera.Contains(genus) || slot is < 1 or > 9) return null;
        var key = Key(text);
        var exact = _stats.FirstOrDefault(s => Key(s) == key);
        if (exact == null && key.Length >= 6) {
            var near = _stats.Where(s => Key(s).Length >= 6 && OneEdit(key, Key(s))).Take(2).ToArray();
            if (near.Length == 1) exact = near[0];
        }
        // Recognize globally before checking the slot: "Fera Critical Hit" and
        // "Critical Hit Resist" must never become the generic "Critical Hit".
        return exact != null && _data.Pools.Single(p => p.Genus == genus).Slots.Single(s => s.Slot == slot).Stats.Contains(exact) ? exact : null;
    }
    private static bool OneEdit(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 1) return false;
        var i = 0; var j = 0; var edits = 0;
        while (i < a.Length && j < b.Length) {
            if (a[i] == b[j]) { i++; j++; continue; }
            if (++edits > 1) return false;
            if (a.Length >= b.Length) i++;
            if (b.Length >= a.Length) j++;
        }
        return edits + (a.Length - i) + (b.Length - j) <= 1;
    }
    public GenusInsightAdvice? For(GameClass cls, GenusInsightPanel panel)
    {
        if (Error != null || panel.Rows.Count is < 1 or > 9 || panel.Rows.Any(r => r.Slot is < 1 or > 9) || panel.Rows.Select(r => r.Slot).Distinct().Count() != panel.Rows.Count) return null;
        var profile = _data.Classes.FirstOrDefault(p => p.Class == cls.ToString());
        var board = profile?.Boards.FirstOrDefault(b => b.Genus == panel.Genus);
        if (board == null) return null;
        var rows = panel.Rows.Select(r => {
            var goal = board.Slots.Single(s => s.Slot == r.Slot);
            var actual = r.Stat == null ? null : Recognize(r.Stat, panel.Genus, r.Slot);
            return new GenusGoalRow(r.Slot, actual, goal.Targets, actual != null && goal.Targets.Contains(actual),
                actual != null && goal.Alternatives.Contains(actual), r.Y, goal.Note);
        }).ToArray();
        return new(profile!.Label, panel.Genus, rows, profile.Note);
    }
}

public static class GenusInsightPanelParser
{
    public static bool IsHeader(string text) => GenusInsightCatalog.Key(text).Replace("lnsight", "insight").Replace("inslght", "insight").Contains("genusinsight");
    public static GenusInsightPanel? Parse(IReadOnlyList<ShopText> rows, int screenHeight, double bodyY, GenusInsightCatalog catalog)
    {
        if (screenHeight < 480 || catalog.Error != null) return null;
        var genus = GenusInsightCatalog.Genera.FirstOrDefault(g => rows.Any(r => GenusInsightCatalog.Key(r.Text).Replace("lnsight", "insight").Contains(GenusInsightCatalog.Key(g) + "insight")));
        var effect = rows.FirstOrDefault(r => GenusInsightCatalog.Key(r.Text).Contains("analysiseffect"));
        if (genus == null || effect == null) return null;
        var scale = screenHeight / 1080d; var pitch = 52.2 * scale;
        var first = effect.Y + effect.Height + 35 * scale;
        var found = new Dictionary<int, GenusInsightRow>();
        foreach (var row in rows) {
            var center = row.Y + row.Height / 2;
            var index = (int)Math.Round((center - first) / pitch) + 1;
            if (index is < 1 or > 9 || Math.Abs(center - (first + (index - 1) * pitch)) > 16 * scale) continue;
            var stat = catalog.Recognize(row.Text, genus, index);
            if (stat != null && !found.ContainsKey(index)) found[index] = new(index, stat, center + bodyY);
        }
        if (found.Count == 0) return null;
        var level = Regex.Match(string.Join(" ", rows.Where(r => r.Y < effect.Y).Select(r => r.Text)), @"\bLv[.\s:]*([0-9]{1,2})\b", RegexOptions.IgnoreCase);
        if (level.Success && int.TryParse(level.Groups[1].Value, out var visible) && visible is >= 1 and <= 10)
            for (var i = 1; i <= Math.Min(9, visible); i++)
                // A target can be shown beside an unread short label, but an
                // unread row never earns a checkmark and never shifts later slots.
                found.TryAdd(i, new(i, null, first + (i - 1) * pitch + bodyY));
        return new(genus, found.OrderBy(p => p.Key).Select(p => p.Value).ToArray(), pitch);
    }
}
