namespace FlowLens.Application.Email;

/// <summary>Sends e-mails (SMTP: Mailpit locally or a real relay; or Brevo's web API where SMTP is blocked).</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
