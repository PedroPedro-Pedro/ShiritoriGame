using GeminiShiritori.Gemini;
using GeminiShiritori.Models;

var tests = new (string Name, Func<Task> Run)[]
{
    ("01 Normal turn is accepted", NormalTurn),
    ("02 Misspelling is corrected", MisspellingCorrected),
    ("03 Not-a-word makes Gemini win", NotAWord),
    ("04 Wrong starting letter makes Gemini win", WrongLetter),
    ("05 Corrected first-letter typo is accepted", CorrectedFirstLetter),
    ("06 Repeated word is rejected", RepeatedWord),
    ("07 Repeated word comparison ignores case and spaces", RepeatedWordCase),
    ("08 Invalid Gemini reply is retried", RetryThenValid),
    ("09 Three invalid Gemini replies give player the win", GeminiRunsOutOfReplies),
    ("10 noWordLeft records the player's word", NoWordLeft),
    ("11 Player rule check happens before noWordLeft", WrongLetterBeforeNoWordLeft),
    ("12 Three unreadable replies throw and record nothing", UnreadableReplies),
    ("13 Service failure propagates and records nothing", ServiceFailure),
    ("14 Malformed input never calls Gemini", MalformedInput),
    ("15 NewGame resets a finished game", NewGameResets)
};

int passed = 0;
foreach (var test in tests)
{
    try
    {
        await test.Run();
        Console.WriteLine($"PASS  {test.Name}");
        passed++;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"FAIL  {test.Name}: {ex.Message}");
    }
}
Console.WriteLine($"\n{passed}/{tests.Length} tests passed.");
return passed == tests.Length ? 0 : 1;

static string Ok(string corrected, string reply, string explanation = "A test definition.") =>
    $$"""{"status":"ok","correctedWord":"{{corrected}}","replyWord":"{{reply}}","explanation":"{{explanation}}"}""";
static string NoWord(string corrected) => $$"""{"status":"noWordLeft","correctedWord":"{{corrected}}","replyWord":null,"explanation":null}""";
static string NotWord() => """{"status":"notAWord","correctedWord":null,"replyWord":null,"explanation":null}""";
static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
static async Task<Shiritori> StartWithApple(FakeGeminiService fake)
{
    var game = new Shiritori(fake);
    MoveResult first = await game.PlayAsync("apple");
    Check(first.Outcome == MoveOutcome.Accepted, "The setup turn should be accepted.");
    return game;
}

static async Task NormalTurn()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "elephant") });
    var game = new Shiritori(fake);
    MoveResult result = await game.PlayAsync("Apple");
    Check(result.Outcome == MoveOutcome.Accepted, "Expected Accepted.");
    Check(game.History.Count == 2 && game.RequiredLetter == 't', "Expected two turns and required letter t.");
    Check(fake.CallCount == 1, "Expected one Gemini call.");
}
static async Task MisspellingCorrected()
{
    var fake = new FakeGeminiService(new[] { Ok("hospital", "lantern") });
    var game = new Shiritori(fake);
    MoveResult result = await game.PlayAsync("hospitel");
    Check(result.Outcome == MoveOutcome.Accepted, "Expected Accepted.");
    Check(result.PlayerTurn!.WasCorrected && result.PlayerTurn.Word == "hospital", "Corrected spelling was not stored.");
}
static async Task NotAWord()
{
    var fake = new FakeGeminiService(new[] { NotWord() });
    var game = new Shiritori(fake);
    MoveResult result = await game.PlayAsync("nzxqk");
    Check(result.Outcome == MoveOutcome.NotAWord && game.State == GameState.GeminiWon, "Expected Gemini win.");
    Check(game.History.Count == 0, "No turns should be recorded.");
}
static async Task WrongLetter()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "elephant"), Ok("banana", "ant") });
    var game = await StartWithApple(fake);
    MoveResult result = await game.PlayAsync("banana");
    Check(result.Outcome == MoveOutcome.WrongLetter && game.State == GameState.GeminiWon, "Expected WrongLetter and Gemini win.");
    Check(game.History.Count == 2, "The losing turn should not be recorded.");
}
static async Task CorrectedFirstLetter()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "eagle"), Ok("elephant", "tiger") });
    var game = await StartWithApple(fake);
    MoveResult result = await game.PlayAsync("elefant");
    Check(result.Outcome == MoveOutcome.Accepted, "The corrected word should pass the required-letter check.");
    Check(result.PlayerTurn!.Word == "elephant" && result.PlayerTurn.WasCorrected, "Expected corrected elephant.");
}
static async Task RepeatedWord()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "eagle"), Ok("eagle", "tiger") });
    var game = await StartWithApple(fake);
    MoveResult result = await game.PlayAsync("eagle");
    Check(result.Outcome == MoveOutcome.AlreadyUsed && game.State == GameState.GeminiWon, "Expected AlreadyUsed.");
}
static async Task RepeatedWordCase()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "eagle"), Ok("eagle", "tiger") });
    var game = await StartWithApple(fake);
    MoveResult result = await game.PlayAsync(" Eagle ");
    Check(result.Outcome == MoveOutcome.AlreadyUsed, "Expected case-insensitive AlreadyUsed.");
}
static async Task RetryThenValid()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "banana"), Ok("apple", "eagle") });
    var game = new Shiritori(fake);
    MoveResult result = await game.PlayAsync("apple");
    Check(result.Outcome == MoveOutcome.Accepted && fake.CallCount == 2, "Expected acceptance after one retry.");
    Check(game.History.Count == 2 && game.History.Turns[1].Word == "eagle", "Only the valid reply should be recorded.");
}
static async Task GeminiRunsOutOfReplies()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "banana"), Ok("apple", "carrot"), Ok("apple", "dog") });
    var game = new Shiritori(fake);
    MoveResult result = await game.PlayAsync("apple");
    Check(result.Outcome == MoveOutcome.PlayerWins && game.State == GameState.PlayerWon, "Expected player win.");
    Check(fake.CallCount == 3 && game.History.Count == 1, "Expected three calls and only the player's word recorded.");
}
static async Task NoWordLeft()
{
    var fake = new FakeGeminiService(new[] { NoWord("quiz") });
    var game = new Shiritori(fake);
    MoveResult result = await game.PlayAsync("quiz");
    Check(result.Outcome == MoveOutcome.PlayerWins && game.State == GameState.PlayerWon, "Expected player win.");
    Check(game.History.Count == 1 && game.History.LastTurn!.Word == "quiz", "Player's turn should be recorded.");
}
static async Task WrongLetterBeforeNoWordLeft()
{
    var fake = new FakeGeminiService(new[] { Ok("apple", "elephant"), NoWord("banana") });
    var game = await StartWithApple(fake);
    MoveResult result = await game.PlayAsync("banana");
    Check(result.Outcome == MoveOutcome.WrongLetter && game.State == GameState.GeminiWon, "WrongLetter must be checked before noWordLeft.");
    Check(game.History.Count == 2, "The invalid player word must not be recorded.");
}
static async Task UnreadableReplies()
{
    var fake = new FakeGeminiService(new[] { "not json", "still not json", "also not json" });
    var game = new Shiritori(fake);
    bool threw = false;
    try { await game.PlayAsync("apple"); }
    catch (FormatException) { threw = true; }
    Check(threw && fake.CallCount == 3 && game.History.Count == 0, "Expected FormatException after three calls and no history.");
}
static async Task ServiceFailure()
{
    var fake = new FakeGeminiService();
    fake.AddException(new HttpRequestException("Test network failure"));
    var game = new Shiritori(fake);
    bool threw = false;
    try { await game.PlayAsync("apple"); }
    catch (HttpRequestException) { threw = true; }
    Check(threw && game.History.Count == 0 && fake.CallCount == 1, "Expected propagated service failure and unchanged history.");
}
static async Task MalformedInput()
{
    var fake = new FakeGeminiService();
    var game = new Shiritori(fake);
    foreach (string word in new[] { "two words", "abc1", "" })
    {
        MoveResult result = await game.PlayAsync(word);
        Check(result.Outcome == MoveOutcome.NotWellFormed, $"'{word}' should be rejected.");
    }
    Check(fake.CallCount == 0, "Gemini must not be called for malformed input.");
}
static async Task NewGameResets()
{
    var fake = new FakeGeminiService(new[] { NoWord("quiz") });
    var game = new Shiritori(fake);
    await game.PlayAsync("quiz");
    Check(game.State == GameState.PlayerWon, "Setup should finish the game.");
    game.NewGame();
    Check(game.History.Count == 0 && game.State == GameState.InProgress && game.RequiredLetter is null, "NewGame did not reset all state.");
}
