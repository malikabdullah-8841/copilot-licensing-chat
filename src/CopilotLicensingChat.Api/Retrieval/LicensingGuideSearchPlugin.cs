using System.ComponentModel;
using CopilotLicensingChat.Api.Configuration;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel;

namespace CopilotLicensingChat.Api.Retrieval;

/// <summary>A chunk returned by the retriever, with its similarity score.</summary>
public sealed record RetrievedChunk(int PageNumber, int ChunkIndex, double Score, string Text);

/// <summary>
/// The retriever, exposed to Semantic Kernel as a plugin function so the
/// orchestration code calls it through the kernel like any other skill.
/// </summary>
public sealed class LicensingGuideSearchPlugin(
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    VectorStoreCollection<ulong, DocumentChunkRecord> collection,
    IOptions<RagOptions> options)
{
    public const string PluginName = "LicensingGuide";
    public const string SearchFunctionName = "Search";

    [KernelFunction(SearchFunctionName)]
    [Description("Searches the Microsoft Copilot Studio Licensing Guide and returns the most relevant passages with page numbers.")]
    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        [Description("A standalone search query")] string query,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var queryVector = await embeddings.GenerateVectorAsync(query, cancellationToken: cancellationToken);

        var results = new List<RetrievedChunk>(settings.TopK);
        await foreach (var hit in collection.SearchAsync(queryVector, settings.TopK, cancellationToken: cancellationToken))
        {
            var score = hit.Score ?? 0;
            if (score < settings.MinScore) continue;
            results.Add(new RetrievedChunk(hit.Record.PageNumber, hit.Record.ChunkIndex, Math.Round(score, 4), hit.Record.Text));
        }

        // Present passages in document order: it reads more naturally and keeps tables together.
        return results.OrderBy(r => r.PageNumber).ThenBy(r => r.ChunkIndex).ToList();
    }
}
