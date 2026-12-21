namespace WiseClothes.Application;

/// <summary>
/// AI provider configuration. <c>Heuristic</c> (default) keeps everything
/// offline with no model; <c>Ollama</c> uses a local LLM/vision model served
/// by Ollama for tagging and outfit generation, falling back to the
/// heuristic/rule implementations whenever the model is unreachable or
/// returns something invalid.
/// </summary>
/// <param name="Provider">Heuristic or Ollama.</param>
/// <param name="OllamaBaseUrl">Ollama HTTP endpoint (default http://localhost:11434).</param>
/// <param name="OllamaTextModel">Model for outfit generation (e.g. qwen2.5:7b-instruct).</param>
/// <param name="OllamaVisionModel">Model for garment tagging (e.g. qwen2.5vl:7b).</param>
public sealed record AiSettings(
    string Provider = "Heuristic",
    string OllamaBaseUrl = "http://localhost:11434",
    string OllamaTextModel = "qwen2.5:7b-instruct",
    string OllamaVisionModel = "qwen2.5vl:7b")
{
    /// <summary>Gets whether the Ollama provider is selected.</summary>
    public bool UsesOllama =>
        string.Equals(Provider, "Ollama", StringComparison.OrdinalIgnoreCase);
}
