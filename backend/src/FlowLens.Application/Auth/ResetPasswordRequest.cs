namespace FlowLens.Application.Auth;

public sealed record ResetPasswordRequest(Guid UserId, string Token, string NewPassword, string ConfirmPassword);
