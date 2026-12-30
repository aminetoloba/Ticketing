using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ticketing.Application.Common.Interfaces;

namespace Ticketing.Infrastructure.Notifications;

public class SmtpAccountNotifier(
    IOptions<EmailSettings> email,
    IOptions<FrontendSettings> frontend,
    ILogger<SmtpAccountNotifier> logger) : IAccountNotifier
{
    public Task SendEmailConfirmationAsync(
    Guid userId, string address, string token, CancellationToken cancellationToken = default) =>
    SendAsync(userId, address, "Confirmez votre adresse e-mail",
        $"Bienvenue ! Confirmez votre adresse en ouvrant ce lien :\n{BuildLink("confirm-email", userId, token)}",
        cancellationToken);

    public Task SendPasswordResetAsync(
        Guid userId, string address, string token, CancellationToken cancellationToken = default) =>
        SendAsync(userId, address, "Réinitialisez votre mot de passe",
            $"Choisissez un nouveau mot de passe en ouvrant ce lien :\n{BuildLink("reset-password", userId, token)}\n\n" +
            "Si vous n'êtes pas à l'origine de cette demande, ignorez cet e-mail.",
            cancellationToken);

    private string BuildLink(string path, Guid userId, string token) =>
        $"{frontend.Value.BaseUrl.TrimEnd('/')}/{path}?userId={userId}&token={Uri.EscapeDataString(token)}";

    private async Task SendAsync(
        Guid userId, string address, string subject, string text, CancellationToken cancellationToken)
    {
        var settings = email.Value;
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(address));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = text };

            using var client = new SmtpClient { Timeout = 10_000 };
            await client.ConnectAsync(settings.Host, settings.Port,
                settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
                cancellationToken);
            if (!string.IsNullOrEmpty(settings.Username))
                await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Envoi de l'e-mail « {Subject} » impossible pour {UserId}", subject, userId);
        }
    }
}