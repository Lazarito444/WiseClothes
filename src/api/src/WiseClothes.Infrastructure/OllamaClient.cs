using System.Text;
using System.Text.Json;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Thin Ollama HTTP client shared by the local AI adapters: one JSON
/// completion call (text or vision) with a hard timeout, returning the raw
/// response string for the caller to parse and validate.
/// </summary>
public sealed class OllamaClient
{
    private readonly HttpClient _http;
    private readonly AiSettings _settings;

    /// <summary>Creates the client.</summary>
    /// <param name="http">HTTP client (timeout configured at registration).</param>
    /// <param name="settings">AI settings (base URL and models).</param>
    public OllamaClient(HttpClient http, AiSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    /// <summary>
    /// Runs one non-streaming JSON completion.
    /// </summary>
    /// <param name="model">Model name.</param>
    /// <param name="prompt">Prompt text.</param>
    /// <param name="imageBase64">Optional image (vision models only).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The model's response text, or null on any failure.</returns>
    public async Task<string?> CompleteJsonAsync(
        string model,
        string prompt,
        string? imageBase64 = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            Dictionary<string, object?> body = new Dictionary<string, object?>
            {
                ["model"] = model,
                ["prompt"] = prompt,
                ["stream"] = false,
                ["format"] = "json",
                ["options"] = new Dictionary<string, object?>
                {
                    ["temperature"] = 0.4,
                    ["num_predict"] = 700,
                },
            };
            if (imageBase64 is not null)
            {
                body["images"] = new[] { imageBase64 };
            }

            using (StringContent content = new StringContent(
                JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json"))
            using (HttpResponseMessage response = await _http
                .PostAsync(new Uri(_settings.OllamaBaseUrl.TrimEnd('/') + "/api/generate"), content, cancellationToken)
                .ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    return doc.RootElement.TryGetProperty("response", out JsonElement value)
                        ? value.GetString()
                        : null;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
