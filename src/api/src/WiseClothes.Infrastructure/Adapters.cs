using System.Security.Cryptography;
using System.Text;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>Local filesystem object storage (dev default behind the port).</summary>
public sealed class LocalObjectStorage : IObjectStorage
{
    private readonly string _root;

    /// <summary>Creates the storage with a root directory.</summary>
    /// <param name="rootPath">Storage root (created when missing).</param>
    public LocalObjectStorage(string rootPath)
    {
        _root = Path.GetFullPath(string.IsNullOrWhiteSpace(rootPath) ? "data/uploads" : rootPath);
        Directory.CreateDirectory(_root);
    }

    /// <summary>Saves content under a folder and returns the storage key.</summary>
    /// <param name="folder">Logical folder.</param>
    /// <param name="fileName">File name inside the folder.</param>
    /// <param name="content">Content stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The storage key relative to the root.</returns>
    public async Task<string> SaveAsync(string folder, string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        string safeFolder = Sanitize(folder);
        string safeName = Sanitize(fileName);
        string directory = Path.Combine(_root, safeFolder);
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, safeName);
        await using (FileStream file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(file, cancellationToken).ConfigureAwait(false);
        }

        return $"{safeFolder}/{safeName}";
    }

    /// <summary>Opens a stored object for reading.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stream, or null when missing.</returns>
    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        string? path = Resolve(key);
        if (path is null || !File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    /// <summary>Deletes a stored object when present.</summary>
    /// <param name="key">Storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        string? path = Resolve(key);
        if (path is not null && File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string? Resolve(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        string path = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
        string rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        return path.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    private static string Sanitize(string value)
    {
        StringBuilder builder = new StringBuilder();
        foreach (char c in value)
        {
            builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == '/' || c == '\\' ? c : '_');
        }

        return builder.ToString().Trim('/', '\\');
    }
}

/// <summary>BCrypt password hashing (cost 12).</summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    /// <summary>Hashes a password with BCrypt.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <returns>The BCrypt hash.</returns>
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, 12);

    /// <summary>Verifies a password against a BCrypt hash.</summary>
    /// <param name="password">Plaintext password.</param>
    /// <param name="hash">Stored hash.</param>
    /// <returns>True when it matches.</returns>
    public bool Verify(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (Exception)
        {
            return false;
        }
    }
}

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
