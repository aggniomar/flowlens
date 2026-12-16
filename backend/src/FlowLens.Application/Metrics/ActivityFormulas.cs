namespace FlowLens.Application.Metrics;

/// <summary>Formulas of the activity KPIs (specification, section 10.2). Pure functions, unit-tested.</summary>
public static class ActivityFormulas
{
    /// <summary>The median; null for an empty list. With an even count: the mean of the two middle values.</summary>
    public static double? Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        if (sorted.Count == 0)
        {
            return null;
        }

        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    /// <summary>The smallest number of authors who together made at least half of the commits. 1 = one person holds the project.</summary>
    public static int BusFactor(IEnumerable<int> commitsPerAuthor)
    {
        var counts = commitsPerAuthor.OrderDescending().ToList();
        var half = counts.Sum() / 2.0;
        var authors = 0;
        var cumulated = 0;
        foreach (var count in counts)
        {
            if (cumulated >= half && authors > 0)
            {
                break;
            }

            cumulated += count;
            authors++;
        }

        return authors;
    }

    /// <summary>Share (%) of the most active author, rounded to 1 decimal; null without commits.</summary>
    public static double? TopShare(IEnumerable<int> commitsPerAuthor)
    {
        var counts = commitsPerAuthor.ToList();
        var total = counts.Sum();
        return total == 0 ? null : Percent(counts.Max(), total);
    }

    /// <summary>Size class of a pull request (lines added + deleted): S ≤ 50, M ≤ 200, L ≤ 500, XL above.</summary>
    public static string SizeBucket(int changedLines) => changedLines switch
    {
        <= 50 => "S",
        <= 200 => "M",
        <= 500 => "L",
        _ => "XL",
    };

    /// <summary>Monday = 0 … Sunday = 6.</summary>
    public static int MondayBasedDay(DayOfWeek day) => ((int)day + 6) % 7;

    /// <summary>Monday 00:00 UTC of the week of the date.</summary>
    public static DateTime WeekStart(DateTime date)
    {
        var day = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        return day.AddDays(-MondayBasedDay(day.DayOfWeek));
    }

    public static double Hours(DateTime start, DateTime end) => (end - start).TotalHours;

    /// <summary>part / total × 100, rounded to 1 decimal.</summary>
    public static double Percent(int part, int total) => Math.Round(part * 100.0 / total, 1);

    public static double? Round(double? value) => value is { } v ? Math.Round(v, 1) : null;
}
