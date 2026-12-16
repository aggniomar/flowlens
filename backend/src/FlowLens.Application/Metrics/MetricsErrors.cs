using FlowLens.Application.Common;

namespace FlowLens.Application.Metrics;

public static class MetricsErrors
{
    public static readonly AppError InvalidPeriod =
        new("invalid-period", "La date de début doit précéder la date de fin.", ErrorKind.Validation);
}
