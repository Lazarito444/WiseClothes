using System.Net;
using System.Text.Json;

namespace WiseClothes.UnitTests;

/// <summary>
/// HTTP handler stub: replies with a canned Ollama-style body (a JSON
/// object whose "response" is the model output string) or an error status,
/// so local-AI adapters are tested without a running model.
/// </summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly string _body;

    /// <summary>Creates a handler returning the given Ollama response text.</summary>
    /// <param name="modelOutput">The model's raw output (typically JSON).</param>
    /// <param name="status">HTTP status to return.</param>
    public StubHttpMessageHandler(string modelOutput, HttpStatusCode status = HttpStatusCode.OK)
    {
        _status = status;
        _body = JsonSerializer.Serialize(new { response = modelOutput });
    }

    /// <summary>Captures the last request body sent (for prompt assertions).</summary>
    public string? LastRequestBody { get; private set; }

    /// <summary>Returns the canned response.</summary>
    /// <param name="request">Incoming request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The canned response.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);
        return new HttpResponseMessage(_status)
        {
            Content = new StringContent(_body, System.Text.Encoding.UTF8, "application/json"),
        };
    }
}
