using Api.Models;

namespace Api.Responses;

public class TransactionResponse
{
    public Guid Id { get; init; }

    public string Reference { get; init; } = string.Empty;

    public int Amount { get; init; }

    public string Currency { get; init; } = string.Empty;

    public string CustomerName { get; init; } = string.Empty;

    public string CustomerEmail { get; init; } = string.Empty;

    public string? CustomerPhone { get; init; }

    public string Status { get; init; } = string.Empty;

    public string? PaymentSessionId { get; init; }

    public string? PaymentId { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public static TransactionResponse From(PaymentTransaction transaction) => new()
    {
        Id = transaction.Id,
        Reference = transaction.Reference,
        Amount = transaction.Amount,
        Currency = transaction.Currency,
        CustomerName = transaction.CustomerName,
        CustomerEmail = transaction.CustomerEmail,
        CustomerPhone = transaction.CustomerPhone,
        Status = transaction.Status,
        PaymentSessionId = transaction.PaymentSessionId,
        PaymentId = transaction.PaymentId,
        CreatedAt = transaction.CreatedAt,
        UpdatedAt = transaction.UpdatedAt
    };
}

