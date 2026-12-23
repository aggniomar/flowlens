namespace FlowLens.Application.Metrics;

/// <summary>The limits of the performance levels (specification, section 10.4), configurable in the "Dora" section.</summary>
public sealed class DoraLevels
{
    public const string SectionName = "Dora";

    private const string Elite = "ELITE";
    private const string High = "HIGH";
    private const string Medium = "MEDIUM";
    private const string Low = "LOW";

    /// <summary>More than one a day; at least one a week; at least one every 30 days.</summary>
    public DoraLimits DeploymentsPerWeek { get; set; } = new() { Elite = 7, High = 1, Medium = 7.0 / 30 };

    /// <summary>Less than a day; up to 7 days; up to 30 days.</summary>
    public DoraLimits LeadTimeHours { get; set; } = new() { Elite = 24, High = 168, Medium = 720 };

    public DoraLimits FailureRatePercent { get; set; } = new() { Elite = 5, High = 10, Medium = 15 };

    /// <summary>Less than an hour; less than a day; up to 7 days.</summary>
    public DoraLimits RecoveryHours { get; set; } = new() { Elite = 1, High = 24, Medium = 168 };

    public string Frequency(double perWeek) =>
        perWeek > DeploymentsPerWeek.Elite ? Elite
        : perWeek >= DeploymentsPerWeek.High ? High
        : perWeek >= DeploymentsPerWeek.Medium ? Medium
        : Low;

    public string LeadTime(double hours) =>
        hours < LeadTimeHours.Elite ? Elite
        : hours <= LeadTimeHours.High ? High
        : hours <= LeadTimeHours.Medium ? Medium
        : Low;

    public string FailureRate(double percent) =>
        percent <= FailureRatePercent.Elite ? Elite
        : percent <= FailureRatePercent.High ? High
        : percent <= FailureRatePercent.Medium ? Medium
        : Low;

    public string Recovery(double hours) =>
        hours < RecoveryHours.Elite ? Elite
        : hours < RecoveryHours.High ? High
        : hours <= RecoveryHours.Medium ? Medium
        : Low;
}

/// <summary>Where a metric changes level; whatever is worse than Medium is Low.</summary>
public sealed class DoraLimits
{
    public double Elite { get; set; }

    public double High { get; set; }

    public double Medium { get; set; }
}
