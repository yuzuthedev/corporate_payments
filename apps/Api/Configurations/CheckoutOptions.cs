namespace Api.Configurations;

public class CheckoutOptions
{
    public const string SectionName = "Checkout";

    public string SecretKey { get; set; } = string.Empty;

    public string PublicKey { get; set; } = string.Empty;

    public string Environment { get; set; } = "sandbox";

    public string BaseUrl => Environment?.Equals("production", StringComparison.OrdinalIgnoreCase) == true
        ? "https://api.checkout.com"
        : "https://api.sandbox.checkout.com";
}

