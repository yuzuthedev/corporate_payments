using System.ComponentModel.DataAnnotations;

namespace Api.Requests;

public class CreatePaymentSessionRequest
{
    [Required]
    [StringLength(50)]
    public string Reference { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Amount { get; set; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "GBP";

    [Required]
    [StringLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string CustomerEmail { get; set; } = string.Empty;

    [Phone]
    public string? CustomerPhone { get; set; }

    [StringLength(100)]
    public string? DisplayName { get; set; }

    [Url]
    public string? SuccessUrl { get; set; }

    [Url]
    public string? FailureUrl { get; set; }

    [StringLength(2, MinimumLength = 2)]
    public string? BillingCountry { get; set; }
}

