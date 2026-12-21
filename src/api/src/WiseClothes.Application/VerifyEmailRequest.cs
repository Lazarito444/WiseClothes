namespace WiseClothes.Application;

/// <summary>Email-verification request carrying the emailed token.</summary>
/// <param name="Token">Plaintext token from the email link.</param>
public sealed record VerifyEmailRequest(string Token);
