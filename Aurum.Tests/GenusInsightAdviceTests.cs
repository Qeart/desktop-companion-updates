using System.Text.Json;
using AionMeter.Core.Events;
using AionMeter.Core.Pets;

namespace Aurum.Tests;

public class GenusInsightAdviceTests
{
    private static string FilePath => Path.Combine(AppContext.BaseDirectory, "bis-data", "genus-insight-advice.json");
    private static GenusInsightData Data() => JsonSerializer.Deserialize<GenusInsightData>(File.ReadAllText(FilePath), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    private static GenusInsightCatalog Catalog() => GenusInsightCatalog.Load(FilePath);
    private static IReadOnlyList<ShopText> Screen(int height = 1080)
    {
        var s = height / 1080d; var rows = new List<ShopText> { new("Fera Insight", 4, 20 * s, 130 * s, 20 * s), new("Lv.10(MAX)", 300 * s, 20 * s, 90 * s, 18 * s), new("Analysis Effect", 20 * s, 74 * s, 170 * s, 20 * s) };
        string[] names = ["Attack Bonus", "HP", "Accuracy Bonus", "Damage Boost", "Attack Bonus", "Fera Accuracy", "Damage Tolerance", "HP", "Critical Hit"];
        for (var i = 0; i < 9; i++) rows.Add(new(names[i], 42 * s, (120 + 52.2 * i) * s, 180 * s, 18 * s));
        return rows;
    }
    [Fact]
    public void Shipped_catalog_covers_all_eight_classes_and_five_Global_boards()
    {
        var data = Data(); Assert.Null(GenusInsightCatalog.Validate(data)); var catalog = Catalog();
        Assert.Equal(360, data.Classes.Sum(c => c.Boards.Sum(b => b.Slots.Length)));
        foreach (var cls in Enum.GetValues<GameClass>().Where(c => c is not GameClass.Unknown and not GameClass.Brawler)) foreach (var genus in GenusInsightCatalog.Genera) {
            var panel = new GenusInsightPanel(genus, Enumerable.Range(1, 9).Select(i => new GenusInsightRow(i, null, i * 52)).ToArray(), 52);
            var advice = catalog.For(cls, panel); Assert.NotNull(advice); Assert.Equal(9, advice.Rows.Count); Assert.All(advice.Rows, r => Assert.False(r.Matches));
        }
    }
    [Theory]
    [InlineData(720)] [InlineData(1080)] [InlineData(1440)] [InlineData(2160)]
    public void Slots_follow_row_geometry_at_different_resolutions(int height)
    {
        var panel = GenusInsightPanelParser.Parse(Screen(height), height, 205 * height / 1080d, Catalog())!;
        Assert.Equal(Enumerable.Range(1, 9), panel.Rows.Select(r => r.Slot)); Assert.Equal("Critical Hit", panel.Rows[8].Stat);
        Assert.Equal(334 * height / 1080d, panel.Rows[0].Y, 3);
    }
    [Fact]
    public void A_missing_OCR_row_does_not_shift_other_slots_or_earn_a_checkmark()
    {
        var catalog = Catalog(); var panel = GenusInsightPanelParser.Parse(Screen().Where(r => r.Text != "Accuracy Bonus").ToArray(), 1080, 205, catalog)!;
        Assert.Null(panel.Rows.Single(r => r.Slot == 3).Stat);
        Assert.Equal("Damage Boost", panel.Rows.Single(r => r.Slot == 4).Stat);
        var advice = catalog.For(GameClass.Chanter, panel)!; Assert.False(advice.Rows.Single(r => r.Slot == 3).Matches);
    }
    [Fact]
    public void The_reported_Fera_board_marks_accuracy_and_crit_but_not_genus_specific_accuracy()
    {
        var catalog = Catalog(); var panel = GenusInsightPanelParser.Parse(Screen(), 1080, 205, catalog)!; var advice = catalog.For(GameClass.Chanter, panel)!;
        Assert.Equal(new[] { 3, 9 }, advice.Rows.Where(r => r.Matches).Select(r => r.Slot));
        Assert.False(advice.Rows.Single(r => r.Slot == 6).Alternative);
        Assert.True(advice.Rows.Single(r => r.Slot == 4).Alternative);
        Assert.Contains("PvE Damage Boost", advice.Rows.Single(r => r.Slot == 4).Targets);
        Assert.Contains("HP increase", advice.Rows.Single(r => r.Slot == 2).Targets);
    }
    [Theory]
    [InlineData("Critical Hit Resist", 9, null)] [InlineData("Critical Damage Boost", 9, null)]
    [InlineData("Fera Critical Hit", 9, "Fera Critical Hit")]
    [InlineData("Fera Accuracy 20", 6, "Fera Accuracy")]
    [InlineData("Accuracy B0nus 24", 3, "Accuracy Bonus")]
    [InlineData("HP 45", 2, "HP")]
    [InlineData("HP increase 2.4%", 2, "HP increase")]
    public void Stat_recognition_does_not_confuse_generic_genus_and_resistance_lines(string text, int slot, string? expected)
        => Assert.Equal(expected, Catalog().Recognize(text, "Fera", slot));
    [Fact]
    public void Class_change_selects_positional_plans_without_reusing_the_previous_class()
    {
        var catalog = Catalog(); var panel = new GenusInsightPanel("Varian", [new(4, "Back Attack Damage Boost", 400)], 52);
        Assert.True(catalog.For(GameClass.Assassin, panel)!.Rows[0].Matches);
        Assert.False(catalog.For(GameClass.Templar, panel)!.Rows[0].Matches);
        Assert.Contains("Front Attack Damage Boost", catalog.For(GameClass.Templar, panel)!.Rows[0].Targets);
        Assert.Null(catalog.For(GameClass.Unknown, panel));
    }
    [Fact]
    public void Special_has_Double_Chance_and_cannot_inherit_PvE_Damage_Boost()
    {
        var catalog = Catalog(); var advice = catalog.For(GameClass.Sorcerer, new("Special", [new(4, "Double Chance 2%", 400)], 52))!;
        Assert.True(advice.Rows[0].Matches); Assert.Null(catalog.Recognize("PvE Damage Boost", "Special", 4));
        Assert.Null(catalog.Recognize("Double Chance", "Fera", 4));
    }
    [Theory]
    [InlineData("Pets Genus Insight", true)] [InlineData("Genus lnsight", true)] [InlineData("Pets Collection Status", false)] [InlineData("Arcana Equip", false)]
    public void Only_the_Genus_Insight_header_enables_the_reader(string text, bool expected)
        => Assert.Equal(expected, GenusInsightPanelParser.IsHeader(text));
    [Fact]
    public void Missing_analysis_section_or_genus_never_guesses_a_board()
    {
        Assert.Null(GenusInsightPanelParser.Parse(Screen().Where(r => r.Text != "Analysis Effect").ToArray(), 1080, 205, Catalog()));
        Assert.Null(GenusInsightPanelParser.Parse(Screen().Where(r => r.Text != "Fera Insight").ToArray(), 1080, 205, Catalog()));
    }
    [Fact]
    public void An_invalid_or_missing_catalog_fails_closed()
    {
        Assert.NotNull(new GenusInsightCatalog(Data() with { Pools = [] }).Error);
        Assert.NotNull(new GenusInsightCatalog(Data() with { Classes = [null!] }).Error);
        Assert.NotNull(GenusInsightCatalog.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json")).Error);
        Assert.Null(Catalog().For(GameClass.Chanter, new("Fera", [new(0, "Attack Bonus", 100)], 52)));
        var d = Data(); var classes = d.Classes.ToArray(); classes[0] = classes[0] with { Class = "Brawler" };
        Assert.NotNull(new GenusInsightCatalog(d with { Classes = classes }).Error);
    }
}
