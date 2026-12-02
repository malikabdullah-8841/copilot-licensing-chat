using Microsoft.Extensions.VectorData;

namespace CopilotLicensingChat.Api.Retrieval;

/// <summary>What is stored in Qdrant for each chunk.</summary>
public sealed class DocumentChunkRecord
{
    public ulong Id { get; set; }

    public string Text { get; set; } = "";

    public int PageNumber { get; set; }

    public int ChunkIndex { get; set; }

    public string Source { get; set; } = "";

    public ReadOnlyMemory<float> Embedding { get; set; }

    /// <summary>Stable id so re-indexing overwrites points instead of adding duplicates.</summary>
    public static ulong MakeId(int pageNumber, int chunkIndex) => (ulong)pageNumber * 10_000UL + (ulong)chunkIndex;

    /// <summary>
    /// Schema defined in code instead of attributes, because the vector size
    /// depends on the configured embedding deployment.
    /// </summary>
    public static VectorStoreCollectionDefinition Definition(int dimensions) => new()
    {
        Properties =
        [
            new VectorStoreKeyProperty(nameof(Id), typeof(ulong)),
            new VectorStoreDataProperty(nameof(Text), typeof(string)) { IsFullTextIndexed = true },
            new VectorStoreDataProperty(nameof(PageNumber), typeof(int)) { IsIndexed = true },
            new VectorStoreDataProperty(nameof(ChunkIndex), typeof(int)),
            new VectorStoreDataProperty(nameof(Source), typeof(string)),
            new VectorStoreVectorProperty(nameof(Embedding), typeof(ReadOnlyMemory<float>), dimensions)
            {
                DistanceFunction = DistanceFunction.CosineSimilarity,
            },
        ],
    };
}
