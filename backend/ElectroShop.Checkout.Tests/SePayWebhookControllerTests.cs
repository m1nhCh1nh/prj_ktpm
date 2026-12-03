using ElectroShop.Api.Modules.Checkout.Payment;
using ElectroShop.Api.Modules.Checkout;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ElectroShop.Checkout.Tests;

public sealed class SePayWebhookControllerTests
{
    [Fact]
    public async Task Valid_incoming_payment_is_forwarded_to_order_lifecycle()
    {
        var lifecycle = new CapturingLifecycle();
        var controller = CreateController(lifecycle);
        controller.Request.Headers.Authorization = "Apikey test-webhook-key";

        var response = await controller.Receive(Payload(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response);
        Assert.Equal(new SePayWebhookResponse(true), ok.Value);
        Assert.Equal(42, lifecycle.OrderId);
        Assert.Equal(1_020_000m, lifecycle.Amount);
        Assert.Equal(987654L.ToString(), lifecycle.TransactionId);
        Assert.Equal(TimeSpan.FromHours(7), lifecycle.TransactionDate.Offset);
    }

    [Fact]
    public async Task Invalid_api_key_is_rejected_without_processing_payment()
    {
        var lifecycle = new CapturingLifecycle();
        var controller = CreateController(lifecycle);
        controller.Request.Headers.Authorization = "Apikey wrong-key";

        var response = await controller.Receive(Payload(), CancellationToken.None);

        var unauthorized = Assert.IsType<ObjectResult>(response);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauthorized.StatusCode);
        Assert.Null(lifecycle.OrderId);
    }

    [Fact]
    public async Task Outgoing_transfer_is_acknowledged_without_confirming_order()
    {
        var lifecycle = new CapturingLifecycle();
        var controller = CreateController(lifecycle);
        controller.Request.Headers.Authorization = "Apikey test-webhook-key";

        var response = await controller.Receive(Payload() with { TransferType = "out" }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(response);
        Assert.Null(lifecycle.OrderId);
    }

    [Fact]
    public async Task Virtual_account_payment_matches_linked_bank_account_and_virtual_account()
    {
        var lifecycle = new CapturingLifecycle();
        var controller = CreateController(lifecycle, new SePayOptions
        {
            Enabled = true,
            WebhookApiKey = "test-webhook-key",
            AccountNumber = "1234567890",
            VirtualAccountNumber = "VA12345"
        });
        controller.Request.Headers.Authorization = "Apikey test-webhook-key";

        var response = await controller.Receive(Payload() with { SubAccount = "VA12345" }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(response);
        Assert.Equal(42, lifecycle.OrderId);
    }

    [Fact]
    public async Task Virtual_account_payment_for_a_different_va_is_ignored()
    {
        var lifecycle = new CapturingLifecycle();
        var controller = CreateController(lifecycle, new SePayOptions
        {
            Enabled = true,
            WebhookApiKey = "test-webhook-key",
            AccountNumber = "1234567890",
            VirtualAccountNumber = "VA12345"
        });
        controller.Request.Headers.Authorization = "Apikey test-webhook-key";

        var response = await controller.Receive(Payload() with { SubAccount = "VA99999" }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(response);
        Assert.Null(lifecycle.OrderId);
    }

    private static SePayWebhookController CreateController(CapturingLifecycle lifecycle)
        => CreateController(lifecycle, new SePayOptions
        {
            Enabled = true,
            WebhookApiKey = "test-webhook-key",
            AccountNumber = "1234567890"
        });

    private static SePayWebhookController CreateController(CapturingLifecycle lifecycle, SePayOptions options)
    {
        var controller = new SePayWebhookController(
            lifecycle,
            Options.Create(options),
            NullLogger<SePayWebhookController>.Instance);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        return controller;
    }

    private static SePayWebhookRequest Payload() => new()
    {
        Id = 987654,
        AccountNumber = "1234567890",
        SubAccount = "",
        TransactionDate = "2026-12-04 01:45:00",
        Content = "ELECTROSHOP DH42",
        TransferType = "in",
        TransferAmount = 1_020_000m
    };

    private sealed class CapturingLifecycle : IOrderLifecycleService
    {
        public int? OrderId { get; private set; }
        public decimal Amount { get; private set; }
        public DateTimeOffset TransactionDate { get; private set; }
        public string? TransactionId { get; private set; }

        public Task<int> CreatePendingOrderAsync(CheckoutRequest request, decimal subTotal, decimal discount,
            decimal vat, decimal shippingFee, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> TransitionStateAsync(int orderId, string targetState, string? note = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<bool> TryConfirmSePayPaymentAsync(int orderId, decimal amount, DateTimeOffset transactionDate,
            string transactionId, CancellationToken cancellationToken = default)
        {
            OrderId = orderId;
            Amount = amount;
            TransactionDate = transactionDate;
            TransactionId = transactionId;
            return Task.FromResult(true);
        }
    }
}
