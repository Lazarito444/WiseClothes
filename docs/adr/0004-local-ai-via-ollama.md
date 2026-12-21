# ADR-0004: Local AI via Ollama (generation and tagging)

- Status: Accepted
- Date: 2026-12-21

## Context

The owner wants AI running locally to avoid per-call costs, on the
development machine (Windows, NVIDIA RTX 4060 Laptop, 8 GB VRAM), migrating
to cloud AI only when scaling out. Generation and tagging already sit
behind ports (`IOutfitGenerator`, `IAiTaggingService`), so the choice is an
adapter, not an architecture change.

## Decision

- **Runtime: Ollama** (`http://localhost:11434`, no API key, HTTP JSON API,
  GPU-accelerated on Windows). Install: `winget install Ollama.Ollama`.
- **Models for 8 GB VRAM** (quantized, fit with room for context):
  - Outfit generation: `qwen2.5:7b-instruct` (default) or `llama3.1:8b`.
  - Garment tagging: `qwen2.5vl:7b` (vision) or the lighter `moondream`.
  - Pull with `ollama pull qwen2.5:7b-instruct` and
    `ollama pull qwen2.5vl:7b`.
- **Wiring:** `Ai:Provider=Ollama` selects `OllamaOutfitGenerator` and
  `OllamaAiTaggingService`. Both **fall back silently** to the rule-based
  generator / heuristic tagger when the model is unreachable, times out, or
  returns invalid JSON (ids and slots are validated). AI never blocks a scan
  or a meter: retakes stay heuristic-validated and free.
- **Cutout stays heuristic for now:** an LLM cannot produce a clean alpha
  mask, so the flood-fill cutout remains. The next local step is ONNX
  segmentation (e.g. u2netp/RMBG) via Microsoft.ML.OnnxRuntime behind the
  same `IAiTaggingService`, with the model file loaded from configuration.
- Cloud migration later means adding an adapter (Azure AI Vision is the
  ADR-0003 recommendation) and flipping `Ai:Provider`.

## Consequences

- [+] Zero per-call AI cost; data never leaves the machine.
- [+] Swappable per environment (heuristic in CI/tests, Ollama locally,
  cloud when scaling) with identical API behavior and metering.
- [-] Model quality varies; the mandatory confirm/correct step and slot
  validation absorb bad output.
- [-] GPU is a fixed cost and serializes under load; the 2-minute client
  timeout covers slow first loads.
- Rotating models: change `Ai:OllamaTextModel` / `Ai:OllamaVisionModel`.
