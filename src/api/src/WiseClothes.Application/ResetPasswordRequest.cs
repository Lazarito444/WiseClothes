namespace WiseClothes.Application;

/// <summary>Completes a password reset with the emailed token.</summary>
/// <param name="Token">Plaintext token from the email link.</param>
/// <param name="NewPassword">New password (minimum 8 characters).</param>
public sealed record ResetPasswordRequest(string Token, string NewPassword);
