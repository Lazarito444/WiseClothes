
namespace WiseClothes.Application;

/// <summary>Result of creating a billing checkout session.</summary>
/// <param name="Url">Hosted checkout page URL to redirect the user to.</param>
/// <param name="SessionId">Checkout session id.</param>
public sealed record CheckoutSessionResult(string Url, string SessionId);
