namespace GeminiShiritori.ViewModels;

public sealed class GameScore
{
    public int GameNumber { get; init; }
    public int WordsSubmitted { get; init; }
    public string Result { get; init; } = string.Empty;
}
