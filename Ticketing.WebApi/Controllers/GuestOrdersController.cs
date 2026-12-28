using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ticketing.Application.Common.Interfaces;
using Ticketing.Application.DTOs.Orders;
using Ticketing.Application.DTOs.Tickets;

namespace Ticketing.WebApi.Controllers;

[ApiController]
[Route("guest/orders")]
[AllowAnonymous]
public class GuestOrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IPaymentService _payments;
    private readonly ITicketService _tickets;
    private readonly IValidator<GuestCreateOrderRequest> _createValidator;
    private readonly IValidator<PayOrderRequest> _payValidator;

    public GuestOrdersController(
        IOrderService orders,
        IPaymentService payments,
        ITicketService tickets,
        IValidator<GuestCreateOrderRequest> createValidator,
        IValidator<PayOrderRequest> payValidator)
    {
        _orders = orders;
        _payments = payments;
        _tickets = tickets;
        _createValidator = createValidator;
        _payValidator = payValidator;
    }

    [HttpPost]
    public async Task<ActionResult<GuestOrderDto>> Create(
        GuestCreateOrderRequest request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _orders.CreateGuestAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> GetById(
        Guid id, [FromQuery] string token, CancellationToken cancellationToken) =>
        Ok(await _orders.GetGuestByIdAsync(id, token, cancellationToken));

    [HttpPost("{id:guid}/pay")]
    public async Task<ActionResult<OrderDto>> Pay(
        Guid id, [FromQuery] string token, PayOrderRequest request,
        CancellationToken cancellationToken)
    {
        await _payValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _payments.PayGuestOrderAsync(id, token, request, cancellationToken));
    }

    [HttpGet("{id:guid}/tickets")]
    public async Task<ActionResult<IReadOnlyList<TicketDto>>> GetTickets(
    Guid id, [FromQuery] string token, CancellationToken cancellationToken) =>
    Ok(await _tickets.GetGuestTicketsAsync(id, token, cancellationToken));

    // Le QR est un secret : on interdit toute mise en cache
    [HttpGet("{id:guid}/tickets/{ticketId:guid}/qr")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetQr(
        Guid id, Guid ticketId, [FromQuery] string token, CancellationToken cancellationToken)
    {
        var png = await _tickets.GetGuestQrAsync(id, ticketId, token, cancellationToken);
        return File(png, "image/png");
    }
}