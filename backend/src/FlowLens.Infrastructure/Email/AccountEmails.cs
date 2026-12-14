using FlowLens.Application.Email;
using FlowLens.Domain.Users;
using FlowLens.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlowLens.Infrastructure.Email;

/// <summary>Builds and sends the account e-mails (confirmation, password reset). Sending errors are logged, not thrown.</summary>
public sealed partial class AccountEmails(
    IEmailSender sender,
    EmailTemplateRenderer renderer,
    IOptions<AppOptions> appOptions,
    ILogger<AccountEmails> logger)
{
    public Task SendConfirmationAsync(User user, string encodedToken, CancellationToken cancellationToken) =>
        SendAsync(
            user,
            "confirm-email",
            "Confirmez votre adresse e-mail - FlowLens",
            BuildLink("confirm-email", user.Id, encodedToken),
            "Bienvenue sur FlowLens ! Confirmez votre adresse e-mail en ouvrant ce lien (valable 24 heures) :",
            cancellationToken);

    public Task SendPasswordResetAsync(User user, string encodedToken, CancellationToken cancellationToken) =>
        SendAsync(
            user,
            "reset-password",
            "Réinitialisation de votre mot de passe - FlowLens",
            BuildLink("reset-password", user.Id, encodedToken),
            "Vous avez demandé à réinitialiser votre mot de passe FlowLens. Ouvrez ce lien (valable 24 heures) :",
            cancellationToken);

    private string BuildLink(string path, Guid userId, string encodedToken) =>
        $"{appOptions.Value.FrontendUrl.TrimEnd('/')}/{path}?userId={userId}&token={Uri.EscapeDataString(encodedToken)}";

    private async Task SendAsync(User user, string template, string subject, string link, string intro, CancellationToken cancellationToken)
    {
        var html = renderer.Render(template, new Dictionary<string, string>
        {
            ["FirstName"] = user.FirstName,
            ["Link"] = link,
        });
        var text = $"Bonjour {user.FirstName},\n\n{intro}\n{link}\n\nSi vous n'êtes pas à l'origine de cette demande, ignorez cet e-mail.\n\nL'équipe FlowLens";

        try
        {
            await sender.SendAsync(
                new EmailMessage(user.Email!, $"{user.FirstName} {user.LastName}", subject, html, text),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The account stays valid: the user can ask for a new link once SMTP is back.
            LogSendFailed(logger, ex, template, user.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not send the {Template} e-mail to user {UserId}")]
    private static partial void LogSendFailed(ILogger logger, Exception exception, string template, Guid userId);
}
