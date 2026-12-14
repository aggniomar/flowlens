namespace FlowLens.Application.Email;

/// <summary>Sends e-mails (SMTP in every environment: Mailpit locally, a real relay in production).</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
