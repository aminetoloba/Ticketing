using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Ticketing.Application.Common.Interfaces;
using Ticketing.Domain.Entities;

namespace Ticketing.Infrastructure.Notifications;

public class SmtpOrderNotifier : IOrderNotifier
{
    private readonly EmailSettings _email;
    private readonly FrontendSettings _frontend;
    private readonly IEventRepository _events;
    private readonly ILogger<SmtpOrderNotifier> _logger;

    public SmtpOrderNotifier(
        IOptions<EmailSettings> email,
        IOptions<FrontendSettings> frontend,
        IEventRepository events,
        ILogger<SmtpOrderNotifier> logger)
    {
        _email = email.Value;
        _frontend = frontend.Value;
        _events = events;
        _logger = logger;
    }

    public async Task SendGuestTicketsLinkAsync(
        Order order, CancellationToken cancellationToken = default)
    {
        if (order.GuestEmail is null || order.GuestToken is null)
            return;

        try
        {
            var @event = await _events.GetByIdAsync(order.EventId, cancellationToken);
            var title = @event?.Title ?? "votre événement";

            var link = $"{_frontend.BaseUrl.TrimEnd('/')}/guest/orders/{order.Id}/tickets"
                     + $"?token={Uri.EscapeDataString(order.GuestToken)}";

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_email.FromName, _email.FromAddress));
            message.To.Add(MailboxAddress.Parse(order.GuestEmail));
            message.Subject = $"Vos billets pour {title}";
            message.Body = new BodyBuilder
            {
                TextBody =
                    "Merci pour votre commande !\n\n" +
                    $"Retrouvez vos billets (QR codes) pour « {title} » sur ce lien privé :\n{link}\n\n" +
                    "Conservez cet e-mail : ce lien est le seul moyen de retrouver vos billets. " +
                    "Ne le partagez pas, toute personne qui l'a peut les utiliser.",
                HtmlBody =
                    "<p>Merci pour votre commande !</p>" +
                    $"<p>Retrouvez vos billets (QR codes) pour <strong>{WebUtility.HtmlEncode(title)}</strong> :</p>" +
                    $"<p><a href=\"{link}\">Voir mes billets</a></p>" +
                    "<p>Conservez cet e-mail : ce lien est le seul moyen de retrouver vos billets. " +
                    "Ne le partagez pas, toute personne qui l'a peut les utiliser.</p>"
            }.ToMessageBody();

            using var client = new SmtpClient { Timeout = 10_000 };
            await client.ConnectAsync(
                _email.Host, _email.Port,
                _email.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
                cancellationToken);

            if (!string.IsNullOrEmpty(_email.Username))
                await client.AuthenticateAsync(_email.Username, _email.Password, cancellationToken);

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception ex)
        {
            // On ne journalise ni l'adresse ni le lien : le jeton est un secret
            _logger.LogError(ex, "Envoi du lien des billets impossible pour la commande {OrderId}", order.Id);
        }
    }
}
