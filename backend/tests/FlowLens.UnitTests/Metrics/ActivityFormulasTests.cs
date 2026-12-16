using FlowLens.Application.Metrics;
using FluentAssertions;

namespace FlowLens.UnitTests.Metrics;

public sealed class ActivityFormulasTests
{
    [Fact]
    public void Median_OfNothing_IsNull() => ActivityFormulas.Median([]).Should().BeNull();

    [Theory]
    [InlineData(new double[] { 5 }, 5)]
    [InlineData(new double[] { 1, 3, 2 }, 2)]
    [InlineData(new double[] { 1, 2, 3, 4 }, 2.5)]
    public void Median_TakesTheMiddleValue(double[] values, double expected) =>
        ActivityFormulas.Median(values).Should().Be(expected);

    [Theory]
    [InlineData(new int[0], 0)]
    [InlineData(new[] { 50, 30, 20 }, 1)]
    [InlineData(new[] { 40, 30, 20, 10 }, 2)]
    [InlineData(new[] { 10, 10, 10, 10 }, 2)]
    [InlineData(new[] { 1, 1, 1 }, 2)]
    public void BusFactor_CountsTheAuthorsWhoMadeHalfOfTheCommits(int[] commits, int expected) =>
        ActivityFormulas.BusFactor(commits).Should().Be(expected);

    [Theory]
    [InlineData(new[] { 60, 40 }, 60.0)]
    [InlineData(new[] { 1, 1, 1 }, 33.3)]
    public void TopShare_IsThePercentOfTheMostActiveAuthor(int[] commits, double expected) =>
        ActivityFormulas.TopShare(commits).Should().Be(expected);

    [Fact]
    public void TopShare_WithoutCommits_IsNull() => ActivityFormulas.TopShare([]).Should().BeNull();

    [Theory]
    [InlineData(0, "S")]
    [InlineData(50, "S")]
    [InlineData(51, "M")]
    [InlineData(200, "M")]
    [InlineData(201, "L")]
    [InlineData(500, "L")]
    [InlineData(501, "XL")]
    public void SizeBucket_ClassifiesPullRequests(int lines, string expected) =>
        ActivityFormulas.SizeBucket(lines).Should().Be(expected);

    [Theory]
    [InlineData(DayOfWeek.Monday, 0)]
    [InlineData(DayOfWeek.Wednesday, 2)]
    [InlineData(DayOfWeek.Sunday, 6)]
    public void MondayBasedDay_StartsTheWeekOnMonday(DayOfWeek day, int expected) =>
        ActivityFormulas.MondayBasedDay(day).Should().Be(expected);

    [Theory]
    [InlineData("2026-12-16T15:00:00Z")]
    [InlineData("2026-12-14T00:00:00Z")]
    [InlineData("2026-12-20T23:00:00Z")]
    public void WeekStart_IsMondayMidnightUtc(string date)
    {
        var start = ActivityFormulas.WeekStart(DateTime.Parse(date, null, System.Globalization.DateTimeStyles.AdjustToUniversal));

        start.Should().Be(new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc));
        start.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Hours_IsTheDurationInHours() =>
        ActivityFormulas.Hours(new DateTime(2026, 12, 1, 10, 0, 0), new DateTime(2026, 12, 1, 13, 30, 0)).Should().Be(3.5);
}
