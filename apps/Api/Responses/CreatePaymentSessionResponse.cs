using System.Text.Json;

namespace Api.Responses;

public class CreatePaymentSessionResponse
{
    public Guid TransactionId { get; set; }

    public JsonElement PaymentSession { get; set; }

    public string PublicKey { get; set; } = string.Empty;

    public string Environment { get; set; } = "sandbox";
}

