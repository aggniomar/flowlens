namespace FlowLens.Application.Common;

/// <summary>A business error. <paramref name="Code"/> becomes the Problem Details <c>type</c>, <paramref name="Title"/> is shown to the user.</summary>
public sealed record AppError(string Code, string Title, ErrorKind Kind);
