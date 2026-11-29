namespace GeminiShiritori.Gemini;

public enum ReplyStatus
{
    Ok = 1,
    NotAWord = 2,
    NoWordLeft = 3
}

public sealed class GeminiReply
{
    public ReplyStatus Status { get; init; }
    public string? CorrectedWord { get; init; }
    public string? ReplyWord { get; init; }
    public string? Explanation { get; init; }
}
