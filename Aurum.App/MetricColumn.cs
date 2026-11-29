namespace Aurum;

/// <summary>Display-only ranking chunks. The protocol does not expose confirmed raid subgroups.</summary>
public sealed class MetricColumn(IReadOnlyList<MetricRow> rows, int firstRank, bool showCaption)
{
    public IReadOnlyList<MetricRow> Rows { get; } = rows;
    public bool ShowCaption { get; } = showCaption;
    public string Caption { get; } = $"{firstRank}–{firstRank + rows.Count - 1}";
}
