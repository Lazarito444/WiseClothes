namespace WiseClothes.Application;

/// <summary>
/// Application error carrying a language-neutral <see cref="Code"/> that
/// clients localize, plus the HTTP status the API should return.
/// </summary>
public sealed class AppException : Exception
{
    /// <summary>Creates an application error.</summary>
    /// <param name="code">Language-neutral error code.</param>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="message">Developer-facing English detail (not localized in clients).</param>
    public AppException(string code, int statusCode, string message)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }

    /// <summary>Gets the language-neutral error code.</summary>
    public string Code { get; }

    /// <summary>Gets the HTTP status code.</summary>
    public int StatusCode { get; }

    /// <summary>Creates a 400 validation error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException Validation(string code, string message) => new AppException(code, 400, message);

    /// <summary>Creates a 404 error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException NotFound(string code, string message) => new AppException(code, 404, message);

    /// <summary>Creates a 409 conflict error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException Conflict(string code, string message) => new AppException(code, 409, message);

    /// <summary>Creates a 429 meter-limit error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException TooManyRequests(string code, string message) => new AppException(code, 429, message);

    /// <summary>Creates a 401 error.</summary>
    /// <param name="code">Language-neutral code.</param>
    /// <param name="message">Developer detail.</param>
    /// <returns>The exception.</returns>
    public static AppException Unauthorized(string code, string message) => new AppException(code, 401, message);
}
