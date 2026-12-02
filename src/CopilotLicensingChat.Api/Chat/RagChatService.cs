using CopilotLicensingChat.Api.Configuration;
using CopilotLicensingChat.Api.Retrieval;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;

namespace CopilotLicensingChat.Api.Chat;

public sealed record ChatSource(int Page, double Score, string Excerpt);

public sealed record ChatTurnResult(string SessionId, string Question, string SearchQuery, string Answer, IReadOnlyList<ChatSource> Sources);

/// <summary>
/// One chat turn, orchestrated with Semantic Kernel:
/// 1. condense the follow-up into a standalone query (prompt function),
/// 2. retrieve passages through the LicensingGuide plugin (vector search in Qdrant),
/// 3. answer with the chat model, grounded on those passages and the session history.
/// </summary>
public sealed class RagChatService(
    Kernel kernel,
    ChatSessionStore sessions,
    IOptions<RagOptions> options,
    ILogger<RagChatService> logger)
{
    private readonly KernelFunction _condense = KernelFunctionFactory.CreateFromPrompt(
        Prompts.CondenseQuestionTemplate,
        new AzureOpenAIPromptExecutionSettings { Temperature = 0 },
        functionName: "CondenseQuestion");

    public async Task<ChatTurnResult> AskAsync(string? sessionId, string question, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(question)) throw new ArgumentException("Question is required.", nameof(question));

        var session = sessions.GetOrCreate(sessionId);
        using var _ = await session.LockAsync(cancellationToken);

        var history = session.History;
        var searchQuery = await CondenseAsync(history, question, cancellationToken);
        var passages = await RetrieveAsync([question, searchQuery], cancellationToken);

        // The prompt for this turn: system rules, the last N turns, then the question with its passages.
        var prompt = new ChatHistory(Prompts.System);
        foreach (var message in ConversationWindow.Select(history, options.Value.MaxHistoryMessages))
        {
            prompt.Add(message);
        }

        prompt.AddUserMessage(Prompts.BuildGroundedQuestion(question, passages));

        var chat = kernel.GetRequiredService<IChatCompletionService>();
        var reply = await chat.GetChatMessageContentAsync(
            prompt,
            new AzureOpenAIPromptExecutionSettings { Temperature = 0 },
            kernel,
            cancellationToken);
        var answer = reply.Content?.Trim() ?? "";

        // Only the plain question and answer go into memory; passages are fetched fresh each turn.
        history.AddUserMessage(question);
        history.AddAssistantMessage(answer);

        logger.LogInformation("Session {Session}: '{Question}' -> query '{Query}', {Count} passages", session.Id, question, searchQuery, passages.Count);

        var sources = passages
            .Select(p => new ChatSource(p.PageNumber, p.Score, p.Text.Length > 220 ? p.Text[..220] + "..." : p.Text))
            .ToList();
        return new ChatTurnResult(session.Id, question, searchQuery, answer, sources);
    }

    private async Task<string> CondenseAsync(ChatHistory history, string question, CancellationToken cancellationToken)
    {
        if (history.Count == 0) return question;

        var turns = ConversationWindow.Select(history, options.Value.MaxHistoryMessages)
            .Select(m => (m.Role == AuthorRole.User ? "User" : "Assistant", m.Content ?? ""));
        var result = await kernel.InvokeAsync(_condense, new KernelArguments
        {
            ["history"] = Prompts.FormatHistoryForCondensing(turns),
            ["question"] = question,
        }, cancellationToken);

        var rewritten = result.GetValue<string>()?.Trim().Trim('"');
        return string.IsNullOrWhiteSpace(rewritten) ? question : rewritten;
    }

    /// <summary>
    /// Searches with the user's own words and with the rewritten query, then merges the hits.
    /// The original wording keeps exact terms ("credit pack", "Managed Environments"); the rewrite
    /// brings in context from earlier turns. Each chunk keeps its best score, and the top K are used.
    /// </summary>
    private async Task<IReadOnlyList<RetrievedChunk>> RetrieveAsync(IEnumerable<string> queries, CancellationToken cancellationToken)
    {
        var merged = new Dictionary<(int Page, int Chunk), RetrievedChunk>();
        foreach (var query in queries.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var result = await kernel.InvokeAsync(
                LicensingGuideSearchPlugin.PluginName,
                LicensingGuideSearchPlugin.SearchFunctionName,
                new KernelArguments { ["query"] = query },
                cancellationToken);

            foreach (var hit in result.GetValue<IReadOnlyList<RetrievedChunk>>() ?? [])
            {
                var key = (hit.PageNumber, hit.ChunkIndex);
                if (!merged.TryGetValue(key, out var existing) || hit.Score > existing.Score)
                {
                    merged[key] = hit;
                }
            }
        }

        return merged.Values
            .OrderByDescending(c => c.Score)
            .Take(options.Value.TopK)
            .OrderBy(c => c.PageNumber)
            .ThenBy(c => c.ChunkIndex)
            .ToList();
    }
}
