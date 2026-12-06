using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hirable.Application.Common.Configuration;
using Hirable.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hirable.Infrastructure.AI;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-4-Hydrogen";
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
}

public sealed class GeminiAiInterviewService : IAiInterviewService, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _geminiOptions;
    private readonly MockInterviewSettingsOptions _interviewSettings;
    private readonly ILogger<GeminiAiInterviewService> _logger;

    public GeminiAiInterviewService(
        IOptions<GeminiOptions> geminiOptions,
        IOptions<MockInterviewSettingsOptions> interviewSettings,
        ILogger<GeminiAiInterviewService> logger,
        HttpClient? httpClient = null)
    {
        _geminiOptions = geminiOptions.Value;
        _interviewSettings = interviewSettings.Value;
        _logger = logger;
        _httpClient = httpClient ?? new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2)
        });
    }

    public Task<string> GenerateOpeningQuestionAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<string> focusSkills,
        CancellationToken ct = default)
    {
        var skillsText = focusSkills.Count > 0 ? string.Join(", ", focusSkills) : targetRole;
        var prompt =
            $"You are a realistic, direct technical interviewer for a {difficultyLevel} {targetRole} role. " +
            $"Focus skills: {skillsText}. " +
            "Ask ONE clear, practical opening technical question. Do not include greetings or extra commentary.";

        return CallGeminiAsync(prompt, jsonMode: false, ct);
    }

    public Task<string> GenerateFollowUpAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<AiInterviewTurnInput> history,
        CancellationToken ct = default)
    {
        var transcript = FormatHistory(history);
        var prompt =
            $"You are a realistic technical interviewer for a {difficultyLevel} {targetRole} role.\n" +
            $"Conversation so far:\n{transcript}\n\n" +
            "Based on the candidate's last answer, ask ONE concise follow-up or next technical question. " +
            "Probe depth and real understanding; do not flatter.";

        return CallGeminiAsync(prompt, jsonMode: false, ct);
    }

    public async Task<AiInterviewEvaluation> EvaluateInterviewAsync(
        string targetRole,
        string difficultyLevel,
        IReadOnlyList<AiInterviewTurnInput> history,
        CancellationToken ct = default)
    {
        var transcript = FormatHistory(history);
        var prompt =
            $"You are an honest, realistic technical interviewer evaluating a {difficultyLevel} {targetRole} candidate.\n" +
            $"Transcript:\n{transcript}\n\n" +
            "Return ONLY a JSON object with this exact schema:\n" +
            "{\n" +
            "  \"overallScore\": <integer 0-100>,\n" +
            "  \"readinessLevel\": \"Not Ready | Needs Practice | Job Ready | Strong\",\n" +
            "  \"summary\": \"<2-3 honest sentences>\",\n" +
            "  \"strengths\": [\"...\"],\n" +
            "  \"weaknesses\": [\"...\"],\n" +
            "  \"recommendedSteps\": [\"...\"]\n" +
            "}";

        var rawJson = await CallGeminiAsync(prompt, jsonMode: true, ct);
        return ParseEvaluation(rawJson);
    }

    private async Task<string> CallGeminiAsync(string prompt, bool jsonMode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_geminiOptions.ApiKey))
        {
            throw new InvalidOperationException("Gemini API key is not configured. Set Gemini__ApiKey in .env or configuration.");
        }

        var model = string.IsNullOrWhiteSpace(_geminiOptions.Model) ? "gemini-2.5-flash" : _geminiOptions.Model;
        var baseUrl = _geminiOptions.BaseUrl.TrimEnd('/');
        var url = $"{baseUrl}/models/{model}:generateContent";

        var generationConfig = new Dictionary<string, object>
        {
            ["maxOutputTokens"] = _interviewSettings.MaxOutputTokens > 0 ? _interviewSettings.MaxOutputTokens : 600,
            ["temperature"] = jsonMode ? 0.2 : 0.6
        };

        if (jsonMode)
        {
            generationConfig["responseMimeType"] = "application/json";
        }

        var body = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("x-goog-api-key", _geminiOptions.ApiKey);

        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Gemini API returned status {StatusCode}", (int)response.StatusCode);
            throw new InvalidOperationException($"Gemini API request failed with status {(int)response.StatusCode}.");
        }

        var payload = await response.Content.ReadFromJsonAsync<GeminiResponse>(JsonOptions, ct);
        var text = payload?.Candidates?
            .FirstOrDefault()?
            .Content?
            .Parts?
            .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.Text))?
            .Text?
            .Trim();

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("Gemini API returned an empty response.");
        }

        return text;
    }

    public static AiInterviewEvaluation ParseEvaluation(string rawJson)
    {
        var cleaned = rawJson.Trim();
        if (cleaned.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = cleaned.IndexOf('\n');
            var lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewline > 0 && lastFence > firstNewline)
            {
                cleaned = cleaned[(firstNewline + 1)..lastFence].Trim();
            }
        }

        var parsed = JsonSerializer.Deserialize<AiInterviewEvaluation>(cleaned, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize Gemini evaluation response.");

        var clampedScore = Math.Clamp(parsed.OverallScore, 0, 100);
        var normalizedReadiness = NormalizeReadinessLevel(parsed.ReadinessLevel, clampedScore);
        var normalizedSummary = string.IsNullOrWhiteSpace(parsed.Summary)
            ? "Evaluation summary unavailable."
            : parsed.Summary.Trim();

        return parsed with
        {
            OverallScore = clampedScore,
            ReadinessLevel = normalizedReadiness,
            Summary = normalizedSummary,
            Strengths = parsed.Strengths ?? [],
            Weaknesses = parsed.Weaknesses ?? [],
            RecommendedSteps = parsed.RecommendedSteps ?? []
        };
    }

    private static readonly string[] AllowedReadinessLevels =
    [
        "Not Ready",
        "Needs Practice",
        "Job Ready",
        "Strong"
    ];

    private static string NormalizeReadinessLevel(string? raw, int clampedScore)
    {
        if (!string.IsNullOrWhiteSpace(raw))
        {
            var trimmed = raw.Trim();
            var matched = AllowedReadinessLevels.FirstOrDefault(
                allowed => string.Equals(allowed, trimmed, StringComparison.OrdinalIgnoreCase));
            if (matched is not null)
                return matched;
        }

        return clampedScore switch
        {
            >= 85 => "Strong",
            >= 65 => "Job Ready",
            >= 40 => "Needs Practice",
            _ => "Not Ready"
        };
    }

    private static string FormatHistory(IReadOnlyList<AiInterviewTurnInput> history)
        => string.Join("\n", history.Select(h => $"{h.Role}: {h.Content}"));

    public void Dispose() => _httpClient.Dispose();

    private sealed record GeminiResponse(
        [property: JsonPropertyName("candidates")] List<GeminiCandidate>? Candidates);

    private sealed record GeminiCandidate(
        [property: JsonPropertyName("content")] GeminiContent? Content);

    private sealed record GeminiContent(
        [property: JsonPropertyName("parts")] List<GeminiPart>? Parts);

    private sealed record GeminiPart(
        [property: JsonPropertyName("text")] string? Text);
}
