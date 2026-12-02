using System.Collections.Concurrent;
using Microsoft.SemanticKernel.ChatCompletion;

namespace CopilotLicensingChat.Api.Chat;

/// <summary>
/// In-memory conversation memory, one Semantic Kernel ChatHistory per session.
/// History lives as long as the process does, which is what the assessment asks for.
/// Only the user's questions and the assistant's answers are stored; retrieved
/// passages are added per turn and never saved, so history stays small.
/// </summary>
public sealed class ChatSessionStore
{
    private readonly ConcurrentDictionary<string, ChatSession> _sessions = new();

    public ChatSession GetOrCreate(string? sessionId)
    {
        var id = string.IsNullOrWhiteSpace(sessionId) ? Guid.NewGuid().ToString("n") : sessionId.Trim();
        return _sessions.GetOrAdd(id, key => new ChatSession(key));
    }

    public bool TryGet(string sessionId, out ChatSession? session) => _sessions.TryGetValue(sessionId, out session);

    public bool Remove(string sessionId) => _sessions.TryRemove(sessionId, out _);
}

public sealed class ChatSession(string id)
{
    private readonly SemaphoreSlim _turnLock = new(1, 1);

    public string Id { get; } = id;

    public ChatHistory History { get; } = new();

    /// <summary>Turns in one session run one at a time so the history stays in order.</summary>
    public async Task<IDisposable> LockAsync(CancellationToken cancellationToken)
    {
        await _turnLock.WaitAsync(cancellationToken);
        return new Releaser(_turnLock);
    }

    private sealed class Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose() => semaphore.Release();
    }
}
