using System.Diagnostics.CodeAnalysis;
using Microsoft.SemanticKernel.Text;

namespace CopilotLicensingChat.Api.Ingestion;

/// <summary>A piece of the document that gets its own embedding.</summary>
public sealed record TextChunk(int PageNumber, int ChunkIndex, string Text);

/// <summary>
/// Splits each page separately with Semantic Kernel's TextChunker:
/// first into lines, then into overlapping paragraph-sized chunks.
/// Chunking per page keeps an exact page number on every chunk, which the
/// chatbot uses for citations. The overlap keeps sentences that sit on a
/// chunk boundary visible to both neighbours.
/// </summary>
public sealed class DocumentChunker
{
    private readonly int _chunkTokens;
    private readonly int _overlapTokens;

    public DocumentChunker(int chunkTokens, int overlapTokens)
    {
        if (chunkTokens <= 0) throw new ArgumentOutOfRangeException(nameof(chunkTokens));
        if (overlapTokens < 0 || overlapTokens >= chunkTokens) throw new ArgumentOutOfRangeException(nameof(overlapTokens));
        _chunkTokens = chunkTokens;
        _overlapTokens = overlapTokens;
    }

    [SuppressMessage("Usage", "SKEXP0050", Justification = "TextChunker is the Semantic Kernel text splitter this assessment asks for.")]
    public IReadOnlyList<TextChunk> Split(IEnumerable<PageText> pages)
    {
        var chunks = new List<TextChunk>();
        foreach (var page in pages)
        {
#pragma warning disable SKEXP0050
            var lines = TextChunker.SplitPlainTextLines(page.Text, maxTokensPerLine: Math.Max(40, _chunkTokens / 4));
            var paragraphs = TextChunker.SplitPlainTextParagraphs(lines, _chunkTokens, _overlapTokens);
#pragma warning restore SKEXP0050

            var index = 0;
            foreach (var paragraph in paragraphs)
            {
                var text = paragraph.Trim();
                if (text.Length < 20) continue; // page footers, lone headings
                chunks.Add(new TextChunk(page.PageNumber, index++, text));
            }
        }

        return chunks;
    }
}
