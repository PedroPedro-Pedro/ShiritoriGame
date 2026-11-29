namespace GeminiShiritori.Models;

public sealed class TurnHistory
{
    private readonly List<Turn> _turns = new();

    public List<Turn> Turns => _turns;
    public Turn? LastTurn => _turns.Count == 0 ? null : _turns[^1];
    public int Count => _turns.Count;

    public void Add(Turn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        _turns.Add(turn);
    }

    public bool Contains(string? word)
    {
        if (string.IsNullOrWhiteSpace(word)) return false;
        return _turns.Any(t => string.Equals(t.Word, word.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public List<string> UsedWords() => _turns.Select(t => t.Word.ToLowerInvariant()).ToList();
    public void Clear() => _turns.Clear();
}
