using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ticketing.Domain.Enums;

public static class StatusLabels
{
    public static string ToLabel(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "en attente",
        OrderStatus.Paid => "payée",
        OrderStatus.Expired => "expirée",
        OrderStatus.Cancelled => "annulée",
        _ => status.ToString()
    };

    public static string ToLabel(this EventStatus status) => status switch
    {
        EventStatus.Draft => "brouillon",
        EventStatus.Published => "publié",
        EventStatus.Postponed => "reporté",
        EventStatus.Cancelled => "annulé",
        EventStatus.Completed => "terminé",
        _ => status.ToString()
    };

    public static string ToLabel(this PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "en attente",
        PaymentStatus.Succeeded => "réussi",
        PaymentStatus.Failed => "échoué",
        PaymentStatus.Refunded => "remboursé",
        _ => status.ToString()
    };

    public static string ToLabel(this TicketStatus status) => status switch
    {
        TicketStatus.Valid => "valide",
        TicketStatus.Used => "utilisé",
        TicketStatus.Cancelled => "annulé",
        _ => status.ToString()
    };
}
