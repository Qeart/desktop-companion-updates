using Aurum.Distribution;

namespace Aurum.Tests;

public sealed class UpdateNoticeTests
{
    [Fact]
    public void Available_and_downloaded_events_notify_once_per_version()
    {
        var gate = new UpdateNoticeGate();
        Assert.True(gate.ShouldShow(new(UpdateStage.Available, "", "0.2.8", "0.2.9")));
        Assert.False(gate.ShouldShow(new(UpdateStage.Available, "", "0.2.8", "0.2.9")));
        Assert.False(gate.ShouldShow(new(UpdateStage.Ready, "", "0.2.8", "0.2.9")));
        Assert.True(gate.ShouldShow(new(UpdateStage.Available, "", "0.2.8", "0.2.10")));
    }

    [Fact]
    public void Downloaded_before_startup_also_notifies()
    {
        var gate = new UpdateNoticeGate();
        Assert.True(gate.ShouldShow(new(UpdateStage.Ready, "", "0.2.8", "0.2.9")));
        Assert.False(gate.ShouldShow(new(UpdateStage.Ready, "", "0.2.8", "0.2.9")));
    }

    [Theory]
    [InlineData(UpdateStage.Idle)]
    [InlineData(UpdateStage.Checking)]
    [InlineData(UpdateStage.Current)]
    [InlineData(UpdateStage.Downloading)]
    [InlineData(UpdateStage.Error)]
    [InlineData(UpdateStage.NotInstalled)]
    public void Other_states_do_not_notify_or_consume_the_version(UpdateStage stage)
    {
        var gate = new UpdateNoticeGate();
        Assert.False(gate.ShouldShow(new(stage, "", "0.2.8", "0.2.9")));
        Assert.True(gate.ShouldShow(new(UpdateStage.Available, "", "0.2.8", "0.2.9")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void No_notice_without_an_offered_version(string? version) =>
        Assert.False(new UpdateNoticeGate().ShouldShow(new(UpdateStage.Available, "", "0.2.8", version)));
}
