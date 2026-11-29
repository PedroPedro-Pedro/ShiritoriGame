using GeminiShiritori.Gemini;

namespace GeminiShiritori.Models;

public sealed class Shiritori
{
    public const int MaxRetries = 2;
    private readonly IGeminiService _service;
    private readonly GeminiProtocol _protocol;

    public TurnHistory History { get; }
    public GameState State { get; private set; } = GameState.InProgress;
    public char? RequiredLetter => History.LastTurn?.LastLetter;

    public Shiritori(IGeminiService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _protocol = new GeminiProtocol();
        History = new TurnHistory();
    }

    public async Task<MoveResult> PlayAsync(string playerWord)
    {
        if (State != GameState.InProgress)
            throw new InvalidOperationException("The game is already over. Start a new game to continue.");

        string originalWord = playerWord?.Trim() ?? string.Empty;
        if (!IsWellFormed(originalWord))
            return new MoveResult(MoveOutcome.NotWellFormed);

        int retriesUsed = 0;
        while (true)
        {
            string prompt = _protocol.BuildPrompt(History.UsedWords(), originalWord);
            string responseText;
            try
            {
                responseText = await _service.AskAsync(prompt);
            }
            catch
            {
                // Service failures are technical failures; let Program report them. No turn is recorded.
                throw;
            }

            GeminiReply reply;
            try
            {
                reply = _protocol.ParseReply(responseText);
            }
            catch (FormatException)
            {
                if (retriesUsed < MaxRetries)
                {
                    retriesUsed++;
                    continue;
                }
                throw;
            }

            if (reply.Status == ReplyStatus.NotAWord)
                return GeminiWins(MoveOutcome.NotAWord);

            string? corrected = reply.CorrectedWord?.Trim().ToLowerInvariant();
            if (!IsWellFormed(corrected))
            {
                if (retriesUsed < MaxRetries) { retriesUsed++; continue; }
                throw new FormatException("Gemini did not provide a valid correctedWord.");
            }

            MoveOutcome? playerProblem = CheckPlayerWord(corrected!);
            if (playerProblem.HasValue)
                return GeminiWins(playerProblem.Value);

            var playerTurn = new Turn(History.Count + 1, Player.Human, corrected!, originalWord, null);

            if (reply.Status == ReplyStatus.NoWordLeft)
                return PlayerWins(playerTurn);

            string? geminiWord = reply.ReplyWord?.Trim().ToLowerInvariant();
            if (!IsValidReplyWord(geminiWord, corrected!))
            {
                if (retriesUsed < MaxRetries) { retriesUsed++; continue; }
                return PlayerWins(playerTurn);
            }

            var geminiTurn = new Turn(History.Count + 2, Player.Gemini, geminiWord!, geminiWord!, reply.Explanation);
            History.Add(playerTurn);
            History.Add(geminiTurn);
            return new MoveResult(MoveOutcome.Accepted, playerTurn, geminiTurn);
        }
    }

    public void NewGame()
    {
        History.Clear();
        State = GameState.InProgress;
    }

    private static bool IsWellFormed(string? word) =>
        !string.IsNullOrEmpty(word) && word.All(char.IsAsciiLetter);

    private MoveOutcome? CheckPlayerWord(string correctedWord)
    {
        if (RequiredLetter.HasValue && correctedWord[0] != RequiredLetter.Value)
            return MoveOutcome.WrongLetter;
        if (History.Contains(correctedWord))
            return MoveOutcome.AlreadyUsed;
        return null;
    }

    private bool IsValidReplyWord(string? word, string correctedWord)
    {
        if (!IsWellFormed(word)) return false;
        if (word![0] != correctedWord[^1]) return false;
        if (string.Equals(word, correctedWord, StringComparison.OrdinalIgnoreCase)) return false;
        return !History.Contains(word);
    }

    private MoveResult GeminiWins(MoveOutcome outcome)
    {
        State = GameState.GeminiWon;
        return new MoveResult(outcome);
    }

    private MoveResult PlayerWins(Turn playerTurn)
    {
        History.Add(playerTurn);
        State = GameState.PlayerWon;
        return new MoveResult(MoveOutcome.PlayerWins, playerTurn);
    }
}
