using FlowLens.Application.Metrics;
using FluentAssertions;

namespace FlowLens.UnitTests.Metrics;

public sealed class DoraFormulasTests
{
    private static readonly DateTime _day = new(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DoraLevels _levels = new();

    [Theory]
    [InlineData("production", true)]
    [InlineData("Prod", true)]
    [InlineData("production/web", true)]
    [InlineData("prod-eu", true)]
    [InlineData("staging", false)]
    [InlineData("product-demo", false)]
    [InlineData("preprod", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsProduction_RecognisesTheEnvironmentName(string? environment, bool expected) =>
        DoraFormulas.IsProduction(environment).Should().Be(expected);

    [Theory]
    [InlineData("success", true)]
    [InlineData("inactive", true)]
    [InlineData("failure", false)]
    [InlineData("failed", false)]
    [InlineData("error", false)]
    [InlineData("in_progress", null)]
    [InlineData("queued", null)]
    [InlineData("canceled", null)]
    [InlineData(null, null)]
    public void Succeeded_ReadsTheDeploymentStatus(string? status, bool? expected) =>
        DoraFormulas.Succeeded(status).Should().Be(expected);

    [Fact]
    public void PerWeek_DividesByTheWeeksOfThePeriod() =>
        DoraFormulas.PerWeek(2, _day, _day.AddDays(14)).Should().Be(1);

    [Fact]
    public void PerWeek_CountsAtLeastOneDay() =>
        DoraFormulas.PerWeek(1, _day, _day.AddHours(2)).Should().BeApproximately(7, 0.001);

    [Fact]
    public void Recovery_OfFailuresInARow_IsOneIncidentFromTheFirstFailure() =>
        Recovery(("prod", 10, false), ("prod", 11, false), ("prod", 13, true)).Should().Equal(3);

    [Fact]
    public void Recovery_ReadsTheOutcomesInOrder() =>
        Recovery(("prod", 13, true), ("prod", 10, false)).Should().Equal(3);

    [Fact]
    public void Recovery_OfAFailureNeverRepaired_IsNotMeasured() =>
        Recovery(("prod", 9, true), ("prod", 10, false)).Should().BeEmpty();

    [Fact]
    public void Recovery_KeepsEnvironmentsApart() =>
        Recovery(("prod", 10, false), ("prod-eu", 11, true), ("prod", 14, true)).Should().Equal(4);

    [Fact]
    public void Recovery_OnlyCountsIncidentsThatStartedInThePeriod()
    {
        (string, DateTime, bool)[] outcomes =
        [
            ("prod", _day.AddHours(1), false), ("prod", _day.AddHours(5), true),
            ("prod", _day.AddHours(6), false), ("prod", _day.AddHours(8), true),
            ("prod", _day.AddHours(20), false), ("prod", _day.AddHours(21), true),
        ];

        DoraFormulas.RecoveryHours(outcomes, _day.AddHours(4), _day.AddHours(20)).Should().Equal(2);
    }

    [Theory]
    [InlineData("Revert \"Add login\"", "revert-12-login", true)]
    [InlineData("Login", "hotfix/login", true)]
    [InlineData("HOTFIX: login", null, true)]
    [InlineData("fix!: login", null, true)]
    [InlineData("fix(api)!: login", null, true)]
    [InlineData("fix: login", "fix/login", false)]
    [InlineData("Add login", null, false)]
    public void IsRework_RecognisesRevertsAndHotfixes(string title, string? branch, bool expected) =>
        DoraFormulas.IsRework(title, branch).Should().Be(expected);

    [Theory]
    [InlineData(7.1, "ELITE")]
    [InlineData(7, "HIGH")]
    [InlineData(1, "HIGH")]
    [InlineData(0.9, "MEDIUM")]
    [InlineData(7.0 / 30, "MEDIUM")]
    [InlineData(0.2, "LOW")]
    public void Frequency_Levels(double perWeek, string expected) => _levels.Frequency(perWeek).Should().Be(expected);

    [Theory]
    [InlineData(23.9, "ELITE")]
    [InlineData(24, "HIGH")]
    [InlineData(168, "HIGH")]
    [InlineData(169, "MEDIUM")]
    [InlineData(720, "MEDIUM")]
    [InlineData(721, "LOW")]
    public void LeadTime_Levels(double hours, string expected) => _levels.LeadTime(hours).Should().Be(expected);

    [Theory]
    [InlineData(0, "ELITE")]
    [InlineData(5, "ELITE")]
    [InlineData(5.1, "HIGH")]
    [InlineData(10, "HIGH")]
    [InlineData(10.1, "MEDIUM")]
    [InlineData(15, "MEDIUM")]
    [InlineData(15.1, "LOW")]
    public void FailureRate_Levels(double percent, string expected) => _levels.FailureRate(percent).Should().Be(expected);

    [Theory]
    [InlineData(0.9, "ELITE")]
    [InlineData(1, "HIGH")]
    [InlineData(23.9, "HIGH")]
    [InlineData(24, "MEDIUM")]
    [InlineData(168, "MEDIUM")]
    [InlineData(169, "LOW")]
    public void Recovery_Levels(double hours, string expected) => _levels.Recovery(hours).Should().Be(expected);

    [Fact]
    public void Measure_WithoutEvents_IsUnavailableWithItsReason() =>
        Measure(null, 0, 3).Should().Be(new DoraMetric("key", null, "hours", "UNAVAILABLE", null, 0, 3, "rien"));

    [Theory]
    [InlineData(2, 3)]
    [InlineData(4, 5)]
    public void Measure_BelowTheMinimum_IsInsufficientAndHidesTheValue(int events, int required) =>
        Measure(6, events, required).Should().Be(new DoraMetric("key", null, "hours", "INSUFFICIENT_DATA", null, events, required, null));

    [Theory]
    [InlineData(3, 3)]
    [InlineData(5, 5)]
    public void Measure_AtTheMinimum_GivesTheValueAndItsLevel(int events, int required) =>
        Measure(6.04, events, required).Should().Be(new DoraMetric("key", 6, "hours", "DIRECT", "ELITE", events, required, null));

    [Fact]
    public void Measure_KeepsARealZero() =>
        DoraFormulas.Measure("key", "percent", "PROXY", 0, 5, 5, "rien", null)
            .Should().Be(new DoraMetric("key", 0, "percent", "PROXY", null, 5, 5, null));

    [Fact]
    public void Measure_DoesNotRoundARareDeploymentToZero() =>
        DoraFormulas.Measure("key", "per_week", "DIRECT", 0.0384, 1, 1, "rien", null).Value.Should().Be(0.038);

    private static DoraMetric Measure(double? value, int events, int required) =>
        DoraFormulas.Measure("key", "hours", "DIRECT", value, events, required, "rien", _levels.LeadTime);

    private static IReadOnlyList<double> Recovery(params (string Group, int Hour, bool Success)[] outcomes) =>
        DoraFormulas.RecoveryHours(outcomes.Select(o => (o.Group, _day.AddHours(o.Hour), o.Success)), null, _day.AddDays(10));
}
