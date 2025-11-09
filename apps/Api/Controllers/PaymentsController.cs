using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Configurations;
using Api.Data;
using Api.Models;
using Api.Requests;
using Api.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentsDbContext _dbContext;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CheckoutOptions _checkoutOptions;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        PaymentsDbContext dbContext,
        IHttpClientFactory httpClientFactory,
        IOptions<CheckoutOptions> checkoutOptions,
        ILogger<PaymentsController> logger)
    {
        _dbContext = dbContext;
        _httpClientFactory = httpClientFactory;
        _checkoutOptions = checkoutOptions.Value;
        _logger = logger;
    }

    [HttpPost("session")]
    public async Task<ActionResult<CreatePaymentSessionResponse>> CreateSession(
        [FromBody] CreatePaymentSessionRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var transaction = new PaymentTransaction
        {
            Reference = request.Reference,
            Amount = request.Amount,
            Currency = request.Currency,
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            CustomerPhone = request.CustomerPhone,
            Status = "Pending"
        };

        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var client = _httpClientFactory.CreateClient("Checkout");
        client.BaseAddress = new Uri(_checkoutOptions.BaseUrl);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _checkoutOptions.SecretKey);

        var payload = new
        {
            amount = request.Amount,
            currency = request.Currency,
            reference = request.Reference,
            display_name = request.DisplayName ?? "Corporate Payments",
            billing = new
            {
                address = new
                {
                    country = request.BillingCountry ?? "GB"
                }
            },
            customer = new
            {
                name = request.CustomerName,
                email = request.CustomerEmail,
                phone = request.CustomerPhone is null
                    ? null
                    : new
                    {
                        number = request.CustomerPhone
                    }
            },
            success_url = request.SuccessUrl ?? "https://example.com/payments/success",
            failure_url = request.FailureUrl ?? "https://example.com/payments/failure",
            metadata = new
            {
                internal_transaction_id = transaction.Id.ToString(),
                transaction_reference = request.Reference
            }
        };

        using var response = await client.PostAsJsonAsync("/payment-sessions", payload, cancellationToken);
        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Checkout.com payment session creation failed. Status: {StatusCode}. Response: {Response}",
                response.StatusCode,
                responseContent);

            return StatusCode(
                (int)response.StatusCode,
                new { message = "Unable to create payment session", details = responseContent });
        }

        using var document = JsonDocument.Parse(responseContent);
        var rootElement = document.RootElement.Clone();

        if (rootElement.TryGetProperty("id", out var idProperty))
        {
            transaction.PaymentSessionId = idProperty.GetString();
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            _logger.LogWarning("Payment session response did not contain an 'id' property.");
        }

        var responseDto = new CreatePaymentSessionResponse
        {
            TransactionId = transaction.Id,
            PaymentSession = rootElement,
            PublicKey = _checkoutOptions.PublicKey,
            Environment = _checkoutOptions.Environment
        };

        return Ok(responseDto);
    }

    [HttpGet("config")]
    public ActionResult<object> GetConfig()
    {
        return Ok(new
        {
            publicKey = _checkoutOptions.PublicKey,
            environment = _checkoutOptions.Environment
        });
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> HandleWebhook([FromBody] JsonElement payload, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received Checkout webhook: {Payload}", payload.ToString());

        if (!payload.TryGetProperty("data", out var dataElement))
        {
            _logger.LogWarning("Webhook payload missing 'data' element.");
            return Ok();
        }

        var metadata = dataElement.TryGetProperty("metadata", out var metadataElement) ? metadataElement : default;
        string? internalId = null;

        if (metadata.ValueKind != JsonValueKind.Undefined &&
            metadata.TryGetProperty("internal_transaction_id", out var metadataId))
        {
            internalId = metadataId.GetString();
        }

        if (!Guid.TryParse(internalId, out var transactionId))
        {
            _logger.LogWarning("Webhook metadata did not contain a valid internal_transaction_id. Value: {Value}", internalId);
            return Ok();
        }

        var transaction = await _dbContext.Transactions.FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);

        if (transaction is null)
        {
            _logger.LogWarning("Transaction {TransactionId} not found when processing webhook.", transactionId);
            return Ok();
        }

        if (dataElement.TryGetProperty("status", out var statusElement))
        {
            transaction.Status = statusElement.GetString() ?? transaction.Status;
        }

        if (dataElement.TryGetProperty("id", out var paymentIdElement))
        {
            transaction.PaymentId = paymentIdElement.GetString();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok();
    }

    [HttpGet("{transactionId:guid}")]
    public async Task<ActionResult<TransactionResponse>> GetTransaction(Guid transactionId, CancellationToken cancellationToken)
    {
        var transaction = await _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);

        if (transaction is null)
        {
            return NotFound();
        }

        return Ok(TransactionResponse.From(transaction));
    }
}

