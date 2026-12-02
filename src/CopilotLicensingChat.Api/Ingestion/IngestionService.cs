using CopilotLicensingChat.Api.Configuration;
using CopilotLicensingChat.Api.Retrieval;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.VectorData;
using Qdrant.Client;

namespace CopilotLicensingChat.Api.Ingestion;

public sealed record IngestionResult(int Pages, int Chunks, bool Skipped);

/// <summary>Loads the PDF, chunks it, embeds every chunk and upserts the vectors into Qdrant.</summary>
public sealed class IngestionService(
    IDocumentLoader loader,
    DocumentChunker chunker,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    VectorStoreCollection<ulong, DocumentChunkRecord> collection,
    QdrantClient qdrant,
    IOptions<QdrantOptions> qdrantOptions,
    IOptions<RagOptions> ragOptions,
    IHostEnvironment environment,
    ILogger<IngestionService> logger)
{
    private const int EmbeddingBatchSize = 32;

    public string DocumentPath => Path.GetFullPath(Path.Combine(environment.ContentRootPath, ragOptions.Value.DocumentPath));

    public async Task<IngestionResult> IngestAsync(bool force, CancellationToken cancellationToken = default)
    {
        await collection.EnsureCollectionExistsAsync(cancellationToken);

        var existing = await qdrant.CountAsync(qdrantOptions.Value.CollectionName, cancellationToken: cancellationToken);
        if (existing > 0 && !force)
        {
            logger.LogInformation("Collection already holds {Count} chunks, skipping ingestion", existing);
            return new IngestionResult(0, (int)existing, Skipped: true);
        }

        if (force && existing > 0)
        {
            await collection.EnsureCollectionDeletedAsync(cancellationToken);
            await collection.EnsureCollectionExistsAsync(cancellationToken);
        }

        var pages = loader.Load(DocumentPath);
        var chunks = chunker.Split(pages);
        logger.LogInformation("Extracted {Pages} pages and {Chunks} chunks from {Path}", pages.Count, chunks.Count, DocumentPath);

        var source = Path.GetFileName(DocumentPath);
        foreach (var batch in chunks.Chunk(EmbeddingBatchSize))
        {
            var vectors = await embeddings.GenerateAsync(batch.Select(c => c.Text), cancellationToken: cancellationToken);
            var records = batch.Zip(vectors, (chunk, vector) => new DocumentChunkRecord
            {
                Id = DocumentChunkRecord.MakeId(chunk.PageNumber, chunk.ChunkIndex),
                Text = chunk.Text,
                PageNumber = chunk.PageNumber,
                ChunkIndex = chunk.ChunkIndex,
                Source = source,
                Embedding = vector.Vector,
            });
            await collection.UpsertAsync(records, cancellationToken);
        }

        logger.LogInformation("Indexed {Chunks} chunks into Qdrant collection {Collection}", chunks.Count, qdrantOptions.Value.CollectionName);
        return new IngestionResult(pages.Count, chunks.Count, Skipped: false);
    }
}
