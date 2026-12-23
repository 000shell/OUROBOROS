using Ouroboros.Core.Detection;
using Xunit;

namespace Ouroboros.Core.Tests;

public class PcCheckTests
{
    [Fact]
    public void AGoodPcHasNoWarning() =>
        Assert.Empty(PcCheck.Evaluate([(144, 144), (59, 60)], 2, (1000, 1000), ("C:", 60, 240)));

    [Fact]
    public void FindsEachProblem()
    {
        var found = PcCheck.Evaluate([(60, 180)], 1, (100, 1000), ("C:", 9, 240));
        Assert.Equal([PcFinding.SlowRefresh, PcFinding.OneMemoryStick, PcFinding.SlowCable, PcFinding.FullDisk], found.Select(w => w.Kind));
        Assert.Equal((60, 180), (found[0].Now, found[0].Max));
    }

    [Fact]
    public void UnknownFactsAreNotProblems() => Assert.Empty(PcCheck.Evaluate([], 0, (100, null), null));

    [Fact]
    public void ALargeDiskIsNotFullAtATenth() => Assert.Empty(PcCheck.Evaluate([], 0, null, ("C:", 200, 4000)));
}
