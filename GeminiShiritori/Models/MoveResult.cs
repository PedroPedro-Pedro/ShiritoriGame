namespace GeminiShiritori.Models;

public enum GameState
{
    InProgress,
    PlayerWon,
    GeminiWon
}

public enum MoveOutcome
{
    Accepted,
    NotWellFormed,
    NotAWord,
    WrongLetter,
    AlreadyUsed,
    PlayerWins
}

public sealed class MoveResult
{
    public MoveOutcome Outcome { get; }
    public Turn? PlayerTurn { get; }
    public Turn? GeminiTurn { get; }

    public MoveResult(MoveOutcome outcome, Turn? playerTurn = null, Turn? geminiTurn = null)
    {
        Outcome = outcome;
        PlayerTurn = playerTurn;
        GeminiTurn = geminiTurn;
    }
}
