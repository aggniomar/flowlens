namespace FlowLens.Application.Common;

/// <summary>Outcome of a use case that returns no value.</summary>
public class Result
{
    protected Result(AppError? error) => Error = error;

    public AppError? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(AppError error) => new(error);

    public static implicit operator Result(AppError error) => Failure(error);
}
