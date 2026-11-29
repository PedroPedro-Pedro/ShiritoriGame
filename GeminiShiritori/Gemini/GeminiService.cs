using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace GeminiShiritori.Gemini;

/// <summary>Calls Google's Gemini REST API. The API key is supplied at runtime and is never stored in source.</summary>
public sealed class GeminiService : IGeminiService, IDisposable
{
    private readonly string _apiKey;
    private readonly string _model;
    private readonly HttpClient _httpClient;

    public GeminiService(string apiKey, string model)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new ArgumentException("API key cannot be blank.", nameof(apiKey));
        if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("Model cannot be blank.", nameof(model));
        _apiKey = apiKey;
        _model = model;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<string> AskAsync(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt)) throw new ArgumentException("Prompt cannot be blank.", nameof(prompt));

        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent?key={Uri.EscapeDataString(_apiKey)}";
        var payload = new
        {
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new { temperature = 0.2, responseMimeType = "application/json" }
        };
        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await _httpClient.PostAsync(url, content);
        string responseText = await response.Content.ReadAsStringAsync();
        response.EnsureSuccessStatusCode();

        using JsonDocument document = JsonDocument.Parse(responseText);
        try
        {
            return document.RootElement.GetProperty("candidates")[0]
                .GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString()
                ?? throw new InvalidOperationException("Gemini returned no text content.");
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new InvalidOperationException("Gemini's API response did not contain a text answer.", ex);
        }
    }

    public void Dispose() => _httpClient.Dispose();
}
