using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ticketing.Application.Common.Interfaces;
using Ticketing.Application.DTOs.Orders;
using Ticketing.WebApi.Authorization;

namespace Ticketing.WebApi.Controllers;

[ApiController]
[Route("orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IPaymentService _payments;
    private readonly IRefundService _refunds;
    private readonly IValidator<CreateOrderRequest> _createValidator;
    private readonly IValidator<PayOrderRequest> _payValidator;

    public OrdersController(
        IOrderService orders,
        IPaymentService payments,
        IRefundService refunds,
        IValidator<CreateOrderRequest> createValidator,
        IValidator<PayOrderRequest> payValidator)
    {
        _orders = orders;
        _payments = payments;
        _refunds = refunds;
        _createValidator = createValidator;
        _payValidator = payValidator;
    }

    [HttpPost]
    [Authorize(Roles = Policies.Buyers)]
    public async Task<ActionResult<OrderDto>> Create(
        CreateOrderRequest request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _orders.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPost("{id:guid}/pay")]
    [Authorize(Roles = Policies.Buyers)]
    public async Task<ActionResult<OrderDto>> Pay(
    Guid id, PayOrderRequest request, CancellationToken cancellationToken)
    {
        await _payValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _payments.PayOrderAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/refund-request")]
    [Authorize(Roles = Policies.Buyers)]
    public async Task<ActionResult<OrderDto>> RequestRefund(
    Guid id, CancellationToken cancellationToken) =>
    Ok(await _refunds.RequestRefundAsync(id, cancellationToken));

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetMine(
        CancellationToken cancellationToken) =>
        Ok(await _orders.GetMineAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> GetById(Guid id, CancellationToken cancellationToken) =>
    Ok(await _orders.GetByIdAsync(id, cancellationToken));

    // Rattache à son compte une commande passée sans compte : le jeton du lien en est la preuve
    [HttpPost("{id:guid}/claim")]
    [Authorize(Roles = Policies.Buyers)]
    public async Task<ActionResult<OrderDto>> Claim(
        Guid id, [FromQuery] string token, CancellationToken cancellationToken) =>
        Ok(await _orders.ClaimGuestOrderAsync(id, token, cancellationToken));
}