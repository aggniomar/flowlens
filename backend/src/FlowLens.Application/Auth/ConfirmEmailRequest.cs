namespace FlowLens.Application.Auth;

public sealed record ConfirmEmailRequest(Guid UserId, string Token);
