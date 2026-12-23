using FlowLens.Application.Metrics;
using FluentAssertions;

namespace FlowLens.UnitTests.Metrics;

public sealed class CommitHistoryTests
{
    // 2 November 2026 is a Monday.
    private static readonly DateTime _monday = new(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _end = _monday.AddDays(20);

    /// <summary>a is written on Monday, but its branch is merged (m) only after Tuesday's deployment of c1.</summary>
    [Fact]
    public void BranchWrittenBeforeADeploymentButMergedAfter_BelongsToTheNextOne()
    {
        CommitNode[] commits =
        [
            Commit("c1", _monday.AddDays(-1)),
            Commit("a", _monday, "c1"),
            Commit("m", _monday.AddDays(2).AddHours(-1), "c1", "a"),
        ];

        LeadTimes(commits, ("c1", _monday.AddDays(1)), ("m", _monday.AddDays(2))).Should().Equal(48);
    }

    [Fact]
    public void FirstDeployment_IsOnlyTheStartingPoint() =>
        LeadTimes([Commit("c1", _monday), Commit("c2", _monday, "c1")], ("c2", _monday.AddDays(1))).Should().BeEmpty();

    [Fact]
    public void UnknownFirstSha_DoesNotCountTheWholePast() =>
        LeadTimes(
            [Commit("c1", _monday), Commit("c2", _monday, "c1")],
            ("not-collected", _monday.AddDays(1)),
            (null, _monday.AddDays(2)),
            ("c2", _monday.AddDays(3))).Should().BeEmpty();

    [Fact]
    public void UnknownShaBetweenTwoDeployments_LeavesItsCommitsToTheNextOne() =>
        LeadTimes(
            [Commit("c1", _monday), Commit("c2", _monday, "c1")],
            ("c1", _monday.AddDays(1)),
            ("not-collected", _monday.AddDays(2)),
            ("c2", _monday.AddDays(3))).Should().Equal(72);

    [Fact]
    public void RollbackToAnOlderVersion_AddsNothing() =>
        LeadTimes(
            [Commit("c1", _monday), Commit("c2", _monday, "c1")],
            ("c1", _monday.AddDays(1)),
            ("c2", _monday.AddDays(2)),
            ("c1", _monday.AddDays(3))).Should().Equal(48);

    [Fact]
    public void CommitDeployedTwice_CountsOnce() =>
        LeadTimes(
            [Commit("c1", _monday), Commit("c2", _monday, "c1")],
            ("c1", _monday.AddDays(1)),
            ("c2", _monday.AddDays(2)),
            ("c2", _monday.AddDays(3))).Should().Equal(48);

    [Fact]
    public void MergeCommits_AreLeftOut()
    {
        CommitNode[] commits =
        [
            Commit("c1", _monday),
            Commit("a", _monday.AddHours(12), "c1"),
            Commit("b", _monday.AddHours(6), "c1"),
            Commit("m", _monday.AddHours(23), "a", "b"),
        ];

        LeadTimes(commits, ("c1", _monday), ("m", _monday.AddDays(1))).Should().BeEquivalentTo([12.0, 18.0]);
    }

    [Fact]
    public void DeploymentsBeforeThePeriod_AreWalkedButNotCounted()
    {
        CommitNode[] commits = [Commit("c1", _monday), Commit("c2", _monday, "c1"), Commit("c3", _monday.AddDays(3), "c2")];

        CommitHistory.LeadTimes(
            commits,
            [("c1", _monday.AddDays(1)), ("c2", _monday.AddDays(2)), ("c3", _monday.AddDays(4))],
            _monday.AddDays(3),
            _end).Should().Equal(24);
    }

    [Fact]
    public void DeploymentsAfterThePeriod_AreNotCounted() =>
        CommitHistory.LeadTimes(
            [Commit("c1", _monday), Commit("c2", _monday, "c1")],
            [("c1", _monday.AddDays(1)), ("c2", _monday.AddDays(5))],
            null,
            _monday.AddDays(5)).Should().BeEmpty("the end of the period is excluded");

    [Fact]
    public void DeploymentsInAnyOrder_AreReadFromTheOldest() =>
        LeadTimes(
            [Commit("c1", _monday), Commit("c2", _monday, "c1")],
            ("c2", _monday.AddDays(2)),
            ("c1", _monday.AddDays(1))).Should().Equal(48);

    [Fact]
    public void CommitDatedAfterItsDeployment_CountsAsZero() =>
        LeadTimes(
            [Commit("c1", _monday), Commit("c2", _monday.AddDays(3), "c1")],
            ("c1", _monday),
            ("c2", _monday.AddDays(2))).Should().Equal(0);

    [Fact]
    public void LongHistory_DoesNotOverflow()
    {
        const int count = 50_000;
        var commits = Enumerable.Range(0, count)
            .Select(i => i == 0 ? Commit("0", _monday) : Commit($"{i}", _monday, $"{i - 1}"));

        LeadTimes(commits, ("0", _monday), ($"{count - 1}", _monday.AddDays(1))).Should().HaveCount(count - 1);
    }

    private static CommitNode Commit(string sha, DateTime at, params string[] parents) => new(sha, parents, at, parents.Length > 1);

    private static IReadOnlyList<double> LeadTimes(IEnumerable<CommitNode> commits, params (string? Sha, DateTime At)[] deployments) =>
        CommitHistory.LeadTimes(commits, deployments, null, _end);
}
