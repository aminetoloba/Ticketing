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
    public async Task SendEmailConfirmationAsync(
        Guid userId, string address, string token, CancellationToken cancellationToken = default)
    {
        var settings = email.Value;
        var link = $"{frontend.Value.BaseUrl.TrimEnd('/')}/confirm-email"
                 + $"?userId={userId}&token={Uri.EscapeDataString(token)}";
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(address));
            message.Subject = "Confirmez votre adresse e-mail";
            message.Body = new TextPart("plain")
            {
                Text = $"Bienvenue ! Confirmez votre adresse en ouvrant ce lien :\n{link}"
            };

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
            logger.LogError(ex, "Envoi de la confirmation impossible pour {UserId}", userId);
        }
    }
}