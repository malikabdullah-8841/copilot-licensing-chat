namespace CopilotLicensingChat.Api.Chat;

/// <summary>Chooses which earlier messages are sent to the model with a new question.</summary>
public static class ConversationWindow
{
    /// <summary>
    /// Returns the most recent <paramref name="maxMessages"/> messages. When the history is longer,
    /// the opening exchange (first question and its answer) is kept in front of the recent messages,
    /// so the model can still answer questions about how the conversation started.
    /// </summary>
    public static IReadOnlyList<T> Select<T>(IReadOnlyList<T> history, int maxMessages)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxMessages, 4);

        if (history.Count <= maxMessages)
        {
            return history.ToList();
        }

        const int openingMessages = 2;
        var recent = history.Skip(history.Count - (maxMessages - openingMessages));
        return history.Take(openingMessages).Concat(recent).ToList();
    }
}
