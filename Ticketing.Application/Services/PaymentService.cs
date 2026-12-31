using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ticketing.Application.Common;
using Ticketing.Application.Common.Interfaces;
using Ticketing.Application.DTOs.Orders;
using Ticketing.Domain.Entities;
using Ticketing.Domain.Enums;
using Ticketing.Domain.Exceptions;

namespace Ticketing.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IOrderRepository _orders;
    private readonly IEventRepository _events;
    private readonly IPaymentGateway _gateway;
    private readonly ICurrentUserService _currentUser;
    private readonly IOrderNotifier _notifier;

    public PaymentService(
        IOrderRepository orders,
        IEventRepository events,
        IPaymentGateway gateway,
        ICurrentUserService currentUser,
        IOrderNotifier notifier)
    {
        _orders = orders;
        _events = events;
        _gateway = gateway;
        _currentUser = currentUser;
        _notifier = notifier;
    }

    public async Task<OrderDto> PayOrderAsync(
        Guid orderId, PayOrderRequest request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId
            ?? throw new AuthException("Utilisateur non authentifié.");

        var order = await _orders.GetByIdForPaymentAsync(orderId, cancellationToken);

        // La commande d'un autre : « introuvable » plutôt que « interdit »,
        // pour ne pas révéler qu'elle existe
        if (order is null || order.UserId != userId)
            throw new NotFoundException("Commande introuvable.");

        return await PayAsync(order, request, cancellationToken);
    }

    public async Task<OrderDto> PayGuestOrderAsync(
    Guid orderId, string token, PayOrderRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdForPaymentAsync(orderId, cancellationToken);

        // Mauvais jeton : même réponse qu'une commande inexistante
        if (order is null || !order.MatchesGuestToken(token))
            throw new NotFoundException("Commande introuvable.");

        return await PayAsync(order, request, cancellationToken);
    }

    // Logique commune : utilisateur connecté ou invité
    private async Task<OrderDto> PayAsync(
        Order order, PayOrderRequest request, CancellationToken cancellationToken)
    {
        // Double clic sur « Payer » : on renvoie la commande déjà payée, sans repayer
        if (order.Status == OrderStatus.Paid)
            return OrderService.ToDto(order);

        if (order.Status != OrderStatus.Pending)
            throw new DomainException($"Impossible de payer une commande au statut « {order.Status.ToLabel()} ».");

        if (order.IsExpired(DateTime.UtcNow))
            throw new DomainException("La réservation a expiré. Recommencez votre commande.");

        // L'événement a pu être annulé depuis la création de la commande
        var eventStatus = await _events.GetStatusAsync(order.EventId, cancellationToken);
        if (eventStatus is not (EventStatus.Published or EventStatus.Postponed))
            throw new DomainException("Cet événement n'est plus ouvert à la vente.");

        // On trace la tentative avant d'appeler le fournisseur
        var payment = Payment.Create(order.Id, order.TotalAmount);
        await _orders.AddPaymentAsync(payment, cancellationToken);
        await _orders.SaveChangesAsync(cancellationToken);

        // Le montant vient de la commande en base, jamais de la requête
        var result = await _gateway.ChargeAsync(
            order.Id, order.TotalAmount, request.PaymentMethod, cancellationToken);

        if (!result.Succeeded)
        {
            payment.MarkAsFailed();
            await _orders.SaveChangesAsync(cancellationToken);
            throw new PaymentFailedException(result.FailureReason ?? "Le paiement a été refusé.");
        }

        try
        {
            payment.MarkAsSucceeded(result.ProviderReference!);
            order.MarkAsPaid(); // génère les billets

            // Un seul enregistrement : paiement, commande et billets, ou rien
            await _orders.SaveChangesAsync(cancellationToken);

            // Invité : on lui envoie le lien de ses billets (sans jamais faire échouer le paiement)
            if (order.UserId is null)
                await _notifier.SendGuestTicketsLinkAsync(order, cancellationToken);

            return OrderService.ToDto(order);
        }
        catch (ConcurrencyConflictException)
        {
            // La commande a changé pendant le paiement : l'argent est encaissé,
            // mais la commande n'est plus payable. On rembourse.
            await RefundAfterConflictAsync(
                payment.Id, result.ProviderReference!, order.TotalAmount, cancellationToken);

            throw new DomainException(
                "La commande a été modifiée pendant le paiement (expirée ou déjà payée). " +
                "Votre paiement a été remboursé.");
        }
    }

    private async Task RefundAfterConflictAsync(
        Guid paymentId, string providerReference, decimal amount, CancellationToken cancellationToken)
    {
        var refund = await _gateway.RefundAsync(providerReference, amount, cancellationToken);

        // Le conflit a vidé le suivi EF : on recharge le paiement
        var payment = await _orders.GetPaymentAsync(paymentId, cancellationToken)
            ?? throw new NotFoundException("Paiement introuvable.");

        payment.MarkAsSucceeded(providerReference);
        if (refund.Succeeded)
            payment.MarkAsRefunded();

        await _orders.SaveChangesAsync(cancellationToken);

        if (!refund.Succeeded)
            throw new DomainException(
                "Le remboursement automatique a échoué. Contactez le support.");
    }
}
