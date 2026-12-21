/// <summary>Stripe checkout creation request (URLs fall back to server config).</summary>
/// <param name="SuccessUrl">Redirect URL after payment.</param>
/// <param name="CancelUrl">Redirect URL on cancellation.</param>
internal sealed record CheckoutRequest(string? SuccessUrl, string? CancelUrl);
