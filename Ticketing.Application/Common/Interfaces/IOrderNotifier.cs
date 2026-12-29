using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ticketing.Domain.Entities;

namespace Ticketing.Application.Common.Interfaces;

public interface IOrderNotifier
{
    // Envoie à l'invité le lien privé de ses billets.
    // Ne lève jamais d'exception : un e-mail raté ne doit pas annuler un paiement.
    Task SendGuestTicketsLinkAsync(Order order, CancellationToken cancellationToken = default);
}
