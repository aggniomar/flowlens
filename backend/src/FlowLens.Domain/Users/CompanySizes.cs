namespace FlowLens.Domain.Users;

/// <summary>Allowed values for <see cref="CompanyInfo.Size"/> (number of employees).</summary>
public static class CompanySizes
{
    public static readonly IReadOnlyList<string> All = ["1-10", "11-50", "51-200", "201-1000", "1000+"];
}
