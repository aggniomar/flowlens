namespace FlowLens.Application.Common;

/// <summary>Outcome of a use case that returns a value on success. Built implicitly from a value or an <see cref="AppError"/>.</summary>
public sealed class Result<T> : Result
{
    private Result(T? value, AppError? error)
        : base(error) => Value = value;

    /// <summary>The value; only meaningful when <see cref="Result.IsSuccess"/> is true.</summary>
    public T? Value { get; }

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(AppError error) => new(default, error);
}
