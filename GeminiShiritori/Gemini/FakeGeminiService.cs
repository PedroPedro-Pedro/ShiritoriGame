namespace GeminiShiritori.Gemini;

/// <summary>Scripted Gemini replacement for deterministic tests; it never accesses the internet.</summary>
public sealed class FakeGeminiService : IGeminiService
{
    private readonly Queue<object> _script = new();
    public List<string> ReceivedPrompts { get; } = new();
    public int CallCount => ReceivedPrompts.Count;

    public FakeGeminiService() { }
    public FakeGeminiService(IEnumerable<string> scriptedReplies)
    {
        ArgumentNullException.ThrowIfNull(scriptedReplies);
        foreach (string reply in scriptedReplies) AddReply(reply);
    }

    public void AddReply(string reply) => _script.Enqueue(reply ?? throw new ArgumentNullException(nameof(reply)));
    public void AddException(Exception exception) => _script.Enqueue(exception ?? throw new ArgumentNullException(nameof(exception)));

    public Task<string> AskAsync(string prompt)
    {
        ReceivedPrompts.Add(prompt);
        if (_script.Count == 0)
            return Task.FromException<string>(new InvalidOperationException("The fake Gemini reply script has been used up."));
        object next = _script.Dequeue();
        return next is Exception exception
            ? Task.FromException<string>(exception)
            : Task.FromResult((string)next);
    }
}
