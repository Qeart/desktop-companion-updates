namespace Aurum;

/// <summary>A confirmed party, or an explicitly labelled ranking fallback.</summary>
public sealed class MetricColumn(IReadOnlyList<MetricRow> rows, int firstRank, bool showCaption, string? caption = null, string? captionTip = null)
{
    public IReadOnlyList<MetricRow> Rows { get; } = rows;
    public bool ShowCaption { get; } = showCaption;
    public string Caption { get; } = caption ?? $"Ranking {firstRank}–{firstRank + rows.Count - 1}";
    public string CaptionTip { get; } = captionTip ?? "Kolejność według wyniku. Brak zapisanego, potwierdzonego podziału party.";
}
