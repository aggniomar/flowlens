namespace FlowLens.Application.Email;

/// <summary>An e-mail ready to send: HTML body plus a plain-text alternative.</summary>
public sealed record EmailMessage(string To, string ToName, string Subject, string HtmlBody, string TextBody);
