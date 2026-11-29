namespace GeminiShiritori.Gemini;

public interface IGeminiService
{
    Task<string> AskAsync(string prompt);
}
