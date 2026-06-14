using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LeadFlowAI.Infrastructure.Services;

public sealed class ClaudeApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ClaudeOptions _options;
    private readonly HttpClient _httpClient;

    public ClaudeApiClient(ClaudeOptions options, HttpClient httpClient)
    {
        _options = options;
        _httpClient = httpClient;

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("Claude ApiKey is required when AI:Provider is Claude.");
        }

        _httpClient.BaseAddress = new Uri("https://api.anthropic.com/v1/");
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _options.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<string> SendMessageAsync(string prompt, int maxTokens, CancellationToken cancellationToken = default)
    {
        var request = new ClaudeMessageRequest(
            _options.Model,
            maxTokens,
            [new ClaudeInputMessage("user", prompt)]);

        using var response = await _httpClient.PostAsJsonAsync("messages", request, JsonOptions, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Claude refused the request. Status: {(int)response.StatusCode} {response.ReasonPhrase}. Response: {responseBody}");
        }

        var message = JsonSerializer.Deserialize<ClaudeMessageResponse>(responseBody, JsonOptions);
        return message?.Content.FirstOrDefault(item => item.Type == "text")?.Text ?? string.Empty;
    }

    private sealed record ClaudeMessageRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("max_tokens")] int MaxTokens,
        [property: JsonPropertyName("messages")] IReadOnlyList<ClaudeInputMessage> Messages);

    private sealed record ClaudeInputMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed class ClaudeMessageResponse
    {
        public List<ClaudeContentBlock> Content { get; set; } = [];
    }

    private sealed class ClaudeContentBlock
    {
        public string Type { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
    }
}
