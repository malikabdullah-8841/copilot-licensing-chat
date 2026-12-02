namespace CopilotLicensingChat.Api.Configuration;

/// <summary>Azure OpenAI settings. The only cloud dependency of the app.</summary>
public sealed class AzureOpenAIOptions
{
    public const string Section = "AzureOpenAI";

    /// <summary>e.g. https://my-resource.openai.azure.com/</summary>
    public string Endpoint { get; set; } = "";

    /// <summary>Optional. When empty the app signs in with DefaultAzureCredential (az login, managed identity, ...).</summary>
    public string? ApiKey { get; set; }

    /// <summary>Deployment name of the chat model, e.g. gpt-4o-mini.</summary>
    public string ChatDeployment { get; set; } = "";

    /// <summary>Deployment name of the embedding model, e.g. text-embedding-3-small.</summary>
    public string EmbeddingDeployment { get; set; } = "";

    /// <summary>Vector size produced by the embedding deployment (1536 for text-embedding-3-small and ada-002).</summary>
    public int EmbeddingDimensions { get; set; } = 1536;

    public void Validate()
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(Endpoint)) missing.Add($"{Section}:Endpoint");
        if (string.IsNullOrWhiteSpace(ChatDeployment)) missing.Add($"{Section}:ChatDeployment");
        if (string.IsNullOrWhiteSpace(EmbeddingDeployment)) missing.Add($"{Section}:EmbeddingDeployment");
        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                "Azure OpenAI is not configured. Set " + string.Join(", ", missing) +
                " in appsettings.Development.json, user secrets or environment variables (see README).");
        }
    }
}

/// <summary>Local Qdrant instance (Docker or native binary).</summary>
public sealed class QdrantOptions
{
    public const string Section = "Qdrant";

    public string Host { get; set; } = "localhost";

    /// <summary>gRPC port used by the .NET client (6334 by default; 6333 is the REST port).</summary>
    public int GrpcPort { get; set; } = 6334;

    public string CollectionName { get; set; } = "copilot-studio-licensing-guide";
}

/// <summary>Knobs for the retrieval-augmented generation pipeline.</summary>
public sealed class RagOptions
{
    public const string Section = "Rag";

    /// <summary>Path to the source PDF, relative to the content root or absolute.</summary>
    public string DocumentPath { get; set; } = "../../data/Microsoft-Copilot-Studio-Licensing-Guide.pdf";

    /// <summary>Approximate tokens per chunk.</summary>
    public int ChunkTokens { get; set; } = 350;

    /// <summary>Approximate tokens repeated between neighbouring chunks.</summary>
    public int ChunkOverlapTokens { get; set; } = 60;

    /// <summary>How many chunks are passed to the model for each question.</summary>
    public int TopK { get; set; } = 8;

    /// <summary>Chunks below this cosine similarity are ignored.</summary>
    public double MinScore { get; set; } = 0.25;

    /// <summary>
    /// How many earlier messages (user + assistant) are sent along with a new question.
    /// The opening exchange is always kept, even when the conversation is longer than this.
    /// </summary>
    public int MaxHistoryMessages { get; set; } = 40;

    /// <summary>Re-embed the document on startup even if the collection already exists.</summary>
    public bool ForceReindexOnStartup { get; set; }
}
