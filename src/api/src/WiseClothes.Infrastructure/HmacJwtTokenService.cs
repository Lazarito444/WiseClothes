using System.Security.Cryptography;
using System.Text;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Minimal HS256 JWT issuer (access tokens, 15 minutes). Validation happens
/// in the API host via JwtBearer with the same secret/issuer/audience.
/// </summary>
public sealed class HmacJwtTokenService : IJwtTokenService
{
    private readonly byte[] _key;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly TimeSpan _lifetime;

    /// <summary>Creates the token service.</summary>
    /// <param name="signingKey">HMAC secret (at least 32 characters recommended).</param>
    /// <param name="issuer">Issuer claim.</param>
    /// <param name="audience">Audience claim.</param>
    /// <param name="lifetimeMinutes">Access token lifetime in minutes.</param>
    public HmacJwtTokenService(string signingKey, string issuer, string audience, int lifetimeMinutes = 15)
    {
        _key = Encoding.UTF8.GetBytes(signingKey ?? string.Empty);
        _issuer = string.IsNullOrWhiteSpace(issuer) ? "wiseclothes" : issuer;
        _audience = string.IsNullOrWhiteSpace(audience) ? "wiseclothes-clients" : audience;
        _lifetime = TimeSpan.FromMinutes(lifetimeMinutes <= 0 ? 15 : lifetimeMinutes);
    }

    /// <summary>Creates a signed access token.</summary>
    /// <param name="userId">User id (sub).</param>
    /// <param name="email">Email claim.</param>
    /// <param name="nowUtc">Issuance instant.</param>
    /// <returns>The token and expiry.</returns>
    public IssuedAccessToken CreateAccessToken(Guid userId, string email, DateTimeOffset nowUtc)
    {
        DateTimeOffset expires = nowUtc.Add(_lifetime);
        string header = Base64UrlEncode(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
        long iat = nowUtc.ToUnixTimeSeconds();
        long exp = expires.ToUnixTimeSeconds();
        string payloadJson = "{\"sub\":\"" + userId.ToString("D") + "\",\"email\":\"" + Escape(email)
            + "\",\"iss\":\"" + Escape(_issuer) + "\",\"aud\":\"" + Escape(_audience)
            + "\",\"iat\":" + iat + ",\"exp\":" + exp + "}";
        string payload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        string signingInput = header + "." + payload;
        using (HMACSHA256 hmac = new HMACSHA256(_key))
        {
            string signature = Base64UrlEncode(hmac.ComputeHash(Encoding.ASCII.GetBytes(signingInput)));
            return new IssuedAccessToken(signingInput + "." + signature, expires);
        }
    }

    /// <summary>Creates a new opaque refresh token plaintext.</summary>
    /// <returns>Base64url of 48 random bytes.</returns>
    public string CreateRefreshToken() => Base64UrlEncode(RandomNumberGenerator.GetBytes(48));

    /// <summary>Encodes bytes as unpadded base64url.</summary>
    /// <param name="bytes">Input bytes.</param>
    /// <returns>Base64url text.</returns>
    public static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static string Escape(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}
