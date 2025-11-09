namespace Api.Models;

public class PaymentTransaction
{
    public Guid Id { get; set; }

    public string Reference { get; set; } = string.Empty;

    public int Amount { get; set; }

    public string Currency { get; set; } = "GBP";

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string? CustomerPhone { get; set; }

    public string Status { get; set; } = "Pending";

    public string? PaymentSessionId { get; set; }

    public string? PaymentId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

