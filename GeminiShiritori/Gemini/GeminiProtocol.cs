using System.Text.Json;
using System.Text.Json.Serialization;

namespace GeminiShiritori.Gemini;

public sealed class GeminiProtocol
{
    private const string Instructions = """
        We are playing English Shiritori. Each word must start with the last letter of the previous word. No word may be used twice.
        I will send a JSON object with these keys:
        "playerWord": the player's word, possibly misspelled
        "usedWords": all earlier words in the game
        Fix the spelling of playerWord, but do not replace it with a different word.
        Then reply with a word that starts with the last letter of the corrected word, is not in usedWords, and is not the corrected word.
        Use only common dictionary words, in lowercase letters, one word.
        Reply with ONLY a JSON object, with no extra text, using these keys:
        "status": "ok", "notAWord" or "noWordLeft"
        "correctedWord": the player's word after fixing the spelling
        "replyWord": your word
        "explanation": a short dictionary definition of replyWord
        Use "notAWord" if playerWord is not an English word you can recognize even after fixing the spelling.
        Use "noWordLeft" if you cannot find a valid reply.
        In both cases, use null for every key that does not apply.
        """;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    private sealed record TurnRequest(string PlayerWord, List<string> UsedWords);

    public string BuildPrompt(List<string> usedWords, string playerWord)
    {
        ArgumentNullException.ThrowIfNull(usedWords);
        ArgumentNullException.ThrowIfNull(playerWord);
        var request = new TurnRequest(playerWord.Trim(), usedWords.Select(w => w.ToLowerInvariant()).ToList());
        return Instructions + Environment.NewLine + Environment.NewLine + JsonSerializer.Serialize(request, JsonOptions);
    }

    public GeminiReply ParseReply(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("Gemini returned an empty response.");

        string json = text.Trim();
        if (json.StartsWith("```", StringComparison.Ordinal))
        {
            int firstBrace = json.IndexOf('{');
            int lastBrace = json.LastIndexOf('}');
            if (firstBrace < 0 || lastBrace < firstBrace)
                throw new FormatException("The code-fenced response did not contain a JSON object.");
            json = json.Substring(firstBrace, lastBrace - firstBrace + 1);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new FormatException("Gemini's response root must be a JSON object.");

            JsonElement root = document.RootElement;
            if (!root.TryGetProperty("status", out JsonElement statusElement) || statusElement.ValueKind != JsonValueKind.String)
                throw new FormatException("Gemini's response is missing a text status.");

            string statusText = statusElement.GetString() ?? string.Empty;
            if (!Enum.TryParse(statusText, ignoreCase: true, out ReplyStatus status) || !Enum.IsDefined(status))
                throw new FormatException($"Unknown Gemini status: {statusText}");

            return new GeminiReply
            {
                Status = status,
                CorrectedWord = ReadOptionalText(root, "correctedWord"),
                ReplyWord = ReadOptionalText(root, "replyWord"),
                Explanation = ReadOptionalText(root, "explanation")
            };
        }
        catch (JsonException ex)
        {
            throw new FormatException("Gemini returned invalid JSON.", ex);
        }
    }

    private static string? ReadOptionalText(JsonElement root, string key)
    {
        if (!root.TryGetProperty(key, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind != JsonValueKind.String)
            throw new FormatException($"Gemini's '{key}' value must be text or null.");
        return value.GetString();
    }
}
