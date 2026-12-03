using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ElectroShop.Api.Modules.Checkout;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ElectroShop.Api.Modules.Checkout.Payment;

/// <summary>Receives and validates incoming SePay bank-transfer notifications.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/webhooks/sepay")]
public sealed class SePayWebhookController(
    IOrderLifecycleService orders,
    IOptions<SePayOptions> options,
    ILogger<SePayWebhookController> logger) : ControllerBase
{
    private const string ApiKeyScheme = "Apikey ";
    private static readonly Regex OrderReferencePattern = new(@"\bDH(?<id>\d+)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private readonly SePayOptions _options = options.Value;

    /// <summary>Processes one SePay incoming-transaction notification.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(SePayWebhookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Receive(
        [FromBody] SePayWebhookRequest payload, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "SePay webhook chưa được bật.");
        if (!IsAuthorized(Request.Headers.Authorization.ToString()))
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "SePay webhook authentication failed.");

        if (payload.Id <= 0 || !payload.TransferType.Equals("in", StringComparison.OrdinalIgnoreCase) ||
            payload.TransferAmount <= 0)
            return Ok(new SePayWebhookResponse(true));
        if (!payload.AccountNumber.Trim().Equals(_options.AccountNumber.Trim(), StringComparison.Ordinal))
        {
            logger.LogWarning("Ignored SePay transaction {TransactionId} for an unexpected bank account.", payload.Id);
            return Ok(new SePayWebhookResponse(true));
        }
        if (!string.IsNullOrWhiteSpace(_options.VirtualAccountNumber) &&
            !payload.SubAccount.Trim().Equals(_options.VirtualAccountNumber.Trim(), StringComparison.Ordinal))
        {
            logger.LogWarning("Ignored SePay transaction {TransactionId} for an unexpected virtual account.", payload.Id);
            return Ok(new SePayWebhookResponse(true));
        }

        var match = OrderReferencePattern.Match(payload.Content);
        if (!match.Success || !int.TryParse(match.Groups["id"].Value, NumberStyles.None,
                CultureInfo.InvariantCulture, out var orderId))
            return Ok(new SePayWebhookResponse(true));

        if (!TryParseTransactionDate(payload.TransactionDate, out var transactionDate))
            return BadRequest(Problem(title: "Thời gian giao dịch SePay không hợp lệ."));

        var confirmed = await orders.TryConfirmSePayPaymentAsync(
            orderId, payload.TransferAmount, transactionDate,
            payload.Id.ToString(CultureInfo.InvariantCulture), cancellationToken);
        if (confirmed)
            logger.LogInformation("SePay transaction {TransactionId} confirmed order {OrderId}", payload.Id, orderId);
        else
            logger.LogWarning("SePay transaction {TransactionId} did not match a pending order {OrderId} and exact amount",
                payload.Id, orderId);

        return Ok(new SePayWebhookResponse(true));
    }

    private bool IsAuthorized(string authorization)
    {
        if (!authorization.StartsWith(ApiKeyScheme, StringComparison.OrdinalIgnoreCase))
            return false;

        var supplied = Encoding.UTF8.GetBytes(authorization[ApiKeyScheme.Length..].Trim());
        var expected = Encoding.UTF8.GetBytes(_options.WebhookApiKey);
        return supplied.Length == expected.Length && CryptographicOperations.FixedTimeEquals(supplied, expected);
    }

    private static bool TryParseTransactionDate(string value, out DateTimeOffset transactionDate)
    {
        if (DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var vietnamLocalTime))
        {
            transactionDate = new DateTimeOffset(
                DateTime.SpecifyKind(vietnamLocalTime, DateTimeKind.Unspecified), TimeSpan.FromHours(7));
            return true;
        }

        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
            out transactionDate);
    }
}

/// <summary>SePay's incoming bank-transfer webhook payload.</summary>
public sealed record SePayWebhookRequest
{
    [JsonPropertyName("id"), Range(1, long.MaxValue)]
    public long Id { get; init; }

    [JsonPropertyName("accountNumber"), Required, StringLength(50)]
    public string AccountNumber { get; init; } = "";

    [JsonPropertyName("subAccount"), StringLength(50)]
    public string SubAccount { get; init; } = "";

    [JsonPropertyName("transactionDate"), Required, StringLength(50)]
    public string TransactionDate { get; init; } = "";

    [JsonPropertyName("content"), Required, StringLength(1000)]
    public string Content { get; init; } = "";

    [JsonPropertyName("transferType"), Required, StringLength(10)]
    public string TransferType { get; init; } = "";

    [JsonPropertyName("transferAmount"), Range(typeof(decimal), "0.01", "999999999999999")]
    public decimal TransferAmount { get; init; }
}

/// <summary>Successful acknowledgement required by SePay for webhook delivery.</summary>
public sealed record SePayWebhookResponse(bool Success);
