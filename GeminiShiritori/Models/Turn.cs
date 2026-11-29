namespace GeminiShiritori.Models;

public enum Player
{
    Human,
    Gemini
}

public sealed class Turn
{
    public int Number { get; }
    public Player Player { get; }
    public string Word { get; }
    public string OriginalWord { get; }
    public string? Explanation { get; }
    public bool WasCorrected => !string.Equals(OriginalWord, Word, StringComparison.OrdinalIgnoreCase);
    public char LastLetter => Word[^1];

    public Turn(int number, Player player, string word, string originalWord, string? explanation)
    {
        if (string.IsNullOrWhiteSpace(word))
            throw new ArgumentException("A turn must contain a word.", nameof(word));

        Number = number;
        Player = player;
        Word = word.Trim().ToLowerInvariant();
        OriginalWord = string.IsNullOrWhiteSpace(originalWord) ? Word : originalWord.Trim();
        Explanation = explanation;
    }
}
