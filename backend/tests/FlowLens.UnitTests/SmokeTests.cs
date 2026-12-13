using FluentAssertions;

namespace FlowLens.UnitTests;

public class SmokeTests
{
    [Fact]
    public void TestInfrastructure_IsWorking()
    {
        var result = 1 + 1;

        result.Should().Be(2);
    }
}
