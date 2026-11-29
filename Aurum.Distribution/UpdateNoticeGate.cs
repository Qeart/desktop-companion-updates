namespace Aurum.Distribution;

/// <summary>Notify once per offered version in this session, including updates downloaded before startup.</summary>
public sealed class UpdateNoticeGate
{
    private readonly HashSet<string> _notified = new(StringComparer.Ordinal);

    public bool ShouldShow(UpdateStatus status) =>
        status.Stage is UpdateStage.Available or UpdateStage.Ready &&
        !string.IsNullOrWhiteSpace(status.NewVersion) && _notified.Add(status.NewVersion);
}
