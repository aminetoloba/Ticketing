using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ticketing.Application.Common;
using Ticketing.Application.Common.Interfaces;
using Ticketing.Application.DTOs.Tickets;
using Ticketing.Domain.Enums;
using Ticketing.Domain.Exceptions;
using Ticketing.Domain.Entities;

namespace Ticketing.Application.Services;

public class TicketService : ITicketService
{
    private readonly ITicketRepository _tickets;
    private readonly IQrCodeGenerator _qrCodes;
    private readonly ICurrentUserService _currentUser;
    private readonly IOrderRepository _orders;

    public TicketService(
        ITicketRepository tickets, IQrCodeGenerator qrCodes,
        ICurrentUserService currentUser, IOrderRepository orders)
    {
        _tickets = tickets;
        _qrCodes = qrCodes;
        _currentUser = currentUser;
        _orders = orders;
    }

    public async Task<IReadOnlyList<TicketDto>> GetMineAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        return await _tickets.GetByUserAsync(userId, cancellationToken);
    }

    public async Task<byte[]> GetQrAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        // Le billet d'un autre : « introuvable » plutôt que « interdit »
        var ticket = await _tickets.GetOwnedAsync(ticketId, userId, cancellationToken)
            ?? throw new NotFoundException("Billet introuvable.");

        return GenerateQr(ticket);
    }

    private Guid RequireUserId() =>
        _currentUser.UserId ?? throw new AuthException("Utilisateur non authentifié.");

    public async Task<IReadOnlyList<TicketDto>> GetGuestTicketsAsync(
    Guid orderId, string token, CancellationToken cancellationToken = default)
    {
        await EnsureGuestAccessAsync(orderId, token, cancellationToken);
        return await _tickets.GetByOrderAsync(orderId, cancellationToken);
    }

    public async Task<byte[]> GetGuestQrAsync(
        Guid orderId, Guid ticketId, string token, CancellationToken cancellationToken = default)
    {
        await EnsureGuestAccessAsync(orderId, token, cancellationToken);

        var ticket = await _tickets.GetInOrderAsync(ticketId, orderId, cancellationToken)
            ?? throw new NotFoundException("Billet introuvable.");

        return GenerateQr(ticket);
    }

    private async Task EnsureGuestAccessAsync(
        Guid orderId, string token, CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(orderId, cancellationToken);

        // Mauvais jeton : même réponse qu'une commande inexistante
        if (order is null || !order.MatchesGuestToken(token))
            throw new NotFoundException("Commande introuvable.");
    }

    private byte[] GenerateQr(Ticket ticket)
    {
        if (ticket.Status != TicketStatus.Valid)
            throw new DomainException($"Ce billet n'est plus valide (statut « {ticket.Status.ToLabel()} »).");

        return _qrCodes.GeneratePng(ticket.Code);
    }
}
