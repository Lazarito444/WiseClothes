namespace WiseClothes.Application;

/// <summary>Account deletion request; the password re-authenticates the user.</summary>
/// <param name="Password">Current password.</param>
public sealed record DeleteAccountRequest(string Password);
