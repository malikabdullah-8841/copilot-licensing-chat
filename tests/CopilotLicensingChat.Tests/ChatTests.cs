using CopilotLicensingChat.Api.Chat;
using CopilotLicensingChat.Api.Retrieval;

namespace CopilotLicensingChat.Tests;

public class ChatTests
{
    [Fact]
    public void Grounded_question_numbers_passages_and_shows_pages()
    {
        var prompt = Prompts.BuildGroundedQuestion("What is a Copilot Credit?",
        [
            new RetrievedChunk(4, 0, 0.82, "Copilot Credits are the common currency..."),
            new RetrievedChunk(6, 2, 0.71, "Credit packs include..."),
        ]);

        Assert.Contains("[1] (page 4)", prompt);
        Assert.Contains("[2] (page 6)", prompt);
        Assert.EndsWith("What is a Copilot Credit?", prompt);
    }

    [Fact]
    public void Grounded_question_says_so_when_nothing_was_retrieved()
    {
        var prompt = Prompts.BuildGroundedQuestion("What is the weather?", []);
        Assert.Contains("No passages", prompt);
    }

    [Fact]
    public void Sessions_are_reused_by_id_and_new_ones_get_an_id()
    {
        var store = new ChatSessionStore();
        var first = store.GetOrCreate(null);
        var again = store.GetOrCreate(first.Id);

        Assert.False(string.IsNullOrWhiteSpace(first.Id));
        Assert.Same(first, again);
        Assert.True(store.Remove(first.Id));
        Assert.False(store.TryGet(first.Id, out _));
    }

    [Theory]
    [InlineData(null, "What is a Copilot Credit?")]
    [InlineData("", "What is a Copilot Credit?")]
    [InlineData("8f2c0a1b-session_1", "What is a Copilot Credit?")]
    public void Valid_chat_requests_pass(string? sessionId, string message)
    {
        Assert.Null(ChatRequestValidator.Validate(sessionId, message));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "   ")]
    [InlineData("../etc/passwd", "hi")]
    [InlineData("has space", "hi")]
    public void Invalid_chat_requests_are_rejected(string? sessionId, string? message)
    {
        Assert.NotNull(ChatRequestValidator.Validate(sessionId, message));
    }

    [Fact]
    public void Very_long_messages_and_session_ids_are_rejected()
    {
        Assert.NotNull(ChatRequestValidator.Validate(null, new string('a', ChatRequestValidator.MaxMessageLength + 1)));
        Assert.NotNull(ChatRequestValidator.Validate(new string('a', 65), "hi"));
    }

    [Fact]
    public void Short_history_is_sent_in_full()
    {
        var history = Enumerable.Range(1, 14).Select(i => $"m{i}").ToList();
        Assert.Equal(history, ConversationWindow.Select(history, 40));
    }

    [Fact]
    public void Long_history_keeps_the_opening_exchange_and_the_latest_messages()
    {
        var history = Enumerable.Range(1, 50).Select(i => $"m{i}").ToList();
        var window = ConversationWindow.Select(history, 10);

        Assert.Equal(10, window.Count);
        Assert.Equal(["m1", "m2"], window.Take(2));
        Assert.Equal(Enumerable.Range(43, 8).Select(i => $"m{i}"), window.Skip(2));
    }

    [Fact]
    public void History_for_condensing_is_trimmed()
    {
        var text = Prompts.FormatHistoryForCondensing([("User", "hi"), ("Assistant", new string('x', 1000))]);
        Assert.StartsWith("User: hi", text);
        Assert.Contains(" ...", text);
    }
}
