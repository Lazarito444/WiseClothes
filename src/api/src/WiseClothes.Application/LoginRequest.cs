
namespace WiseClothes.Application;

/// <summary>Sign-in request.</summary>
/// <param name="Email">Email address.</param>
/// <param name="Password">Password.</param>
public sealed record LoginRequest(string Email, string Password);
