namespace WiseClothes.Application;

/// <summary>Password-reset request; always answered generically to avoid account enumeration.</summary>
/// <param name="Email">Account email.</param>
public sealed record ForgotPasswordRequest(string Email);
