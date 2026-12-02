using System.Text;
using CopilotLicensingChat.Api.Retrieval;

namespace CopilotLicensingChat.Api.Chat;

/// <summary>All prompt text in one place, so it is easy to review and test.</summary>
public static class Prompts
{
    public const string System = """
        You are an assistant that answers questions about the Microsoft Copilot Studio Licensing Guide.

        Rules:
        - Questions about this conversation itself (for example "what was the first question I asked?" or "what did you say about credit packs?") are answered from the chat history, not from the passages, and need no citation. Never answer them with "The licensing guide does not cover this." Questions repeated earlier in the conversation are still answered from the history.
        - Answer questions about licensing only from the numbered passages provided with each question. Do not use outside knowledge about Microsoft products or prices.
        - Cite the page for every fact from the guide, in the form [p. N]. Use the page numbers given with the passages.
        - If a licensing question is not answered by the passages, say: "The licensing guide does not cover this." and stop. Do not guess.
        - When the user refers to an earlier answer ("based on your previous answer", "compare that with..."), use the earlier turns in the chat history together with the passages.
        - Be precise with numbers, units and prices. Keep answers short and well structured.
        - Format answers as short paragraphs and "-" bullet points. Do not use Markdown tables or headings; the answer is shown as plain text.
        """;

    /// <summary>
    /// Semantic Kernel prompt template that turns a follow-up into a standalone search query.
    /// Variables: history, question.
    /// </summary>
    public const string CondenseQuestionTemplate = """
        Rewrite the user's latest message as one standalone search query for a document about Microsoft Copilot Studio licensing.
        If the latest message already makes sense on its own, return it unchanged.
        Otherwise resolve pronouns and references like "it", "that" or "your answer to question 5" using the conversation, and keep the user's own wording and terms.
        If the latest message is only about the conversation itself (for example "what was my first question?"), return it unchanged.
        Return only the query, nothing else.

        Conversation:
        {{$history}}

        Latest message: {{$question}}

        Standalone query:
        """;

    public static string FormatHistoryForCondensing(IEnumerable<(string Role, string Content)> turns)
    {
        var builder = new StringBuilder();
        foreach (var (role, content) in turns)
        {
            builder.Append(role).Append(": ").AppendLine(content.Length > 600 ? content[..600] + " ..." : content);
        }

        return builder.ToString().Trim();
    }

    public static string BuildGroundedQuestion(string question, IReadOnlyList<RetrievedChunk> passages)
    {
        var builder = new StringBuilder();
        if (passages.Count == 0)
        {
            builder.AppendLine("No passages from the licensing guide matched this question.");
        }
        else
        {
            builder.AppendLine("Passages from the Microsoft Copilot Studio Licensing Guide:");
            for (var i = 0; i < passages.Count; i++)
            {
                var p = passages[i];
                builder.Append('[').Append(i + 1).Append("] (page ").Append(p.PageNumber).AppendLine(")");
                builder.AppendLine(p.Text);
                builder.AppendLine();
            }
        }

        builder.AppendLine("Question:");
        builder.Append(question);
        return builder.ToString();
    }
}
