namespace FlowLens.Application.Auth;

/// <summary>Body of the endpoints that only need an e-mail address (resend confirmation, forgot password).</summary>
public sealed record EmailRequest(string Email);
