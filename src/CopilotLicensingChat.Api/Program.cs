using Azure.Core;
using Azure.Identity;
using CopilotLicensingChat.Api.Chat;
using CopilotLicensingChat.Api.Configuration;
using CopilotLicensingChat.Api.Ingestion;
using CopilotLicensingChat.Api.Retrieval;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.Qdrant;
using Qdrant.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AzureOpenAIOptions>(builder.Configuration.GetSection(AzureOpenAIOptions.Section));
builder.Services.Configure<QdrantOptions>(builder.Configuration.GetSection(QdrantOptions.Section));
builder.Services.Configure<RagOptions>(builder.Configuration.GetSection(RagOptions.Section));

var azure = builder.Configuration.GetSection(AzureOpenAIOptions.Section).Get<AzureOpenAIOptions>() ?? new AzureOpenAIOptions();
azure.Validate();
var qdrantSettings = builder.Configuration.GetSection(QdrantOptions.Section).Get<QdrantOptions>() ?? new QdrantOptions();
var ragSettings = builder.Configuration.GetSection(RagOptions.Section).Get<RagOptions>() ?? new RagOptions();

// Semantic Kernel: Azure OpenAI chat + embeddings. API key if one is configured, otherwise Entra ID (az login).
var kernelBuilder = builder.Services.AddKernel();
if (!string.IsNullOrWhiteSpace(azure.ApiKey))
{
    kernelBuilder.AddAzureOpenAIChatCompletion(azure.ChatDeployment, azure.Endpoint, azure.ApiKey);
    kernelBuilder.AddAzureOpenAIEmbeddingGenerator(azure.EmbeddingDeployment, azure.Endpoint, azure.ApiKey, dimensions: azure.EmbeddingDimensions);
}
else
{
    TokenCredential credential = new DefaultAzureCredential();
    kernelBuilder.AddAzureOpenAIChatCompletion(azure.ChatDeployment, azure.Endpoint, credential);
    kernelBuilder.AddAzureOpenAIEmbeddingGenerator(azure.EmbeddingDeployment, azure.Endpoint, credential, dimensions: azure.EmbeddingDimensions);
}

// Local Qdrant vector store and the one collection this app uses.
builder.Services.AddSingleton(_ => new QdrantClient(qdrantSettings.Host, qdrantSettings.GrpcPort));
builder.Services.AddSingleton(sp => new QdrantVectorStore(sp.GetRequiredService<QdrantClient>(), ownsClient: false));
builder.Services.AddSingleton<VectorStoreCollection<ulong, DocumentChunkRecord>>(sp =>
    sp.GetRequiredService<QdrantVectorStore>().GetCollection<ulong, DocumentChunkRecord>(
        qdrantSettings.CollectionName,
        DocumentChunkRecord.Definition(azure.EmbeddingDimensions)));

// Ingestion, retrieval (as a Semantic Kernel plugin) and chat.
builder.Services.AddSingleton<IDocumentLoader, PdfDocumentLoader>();
builder.Services.AddSingleton(new DocumentChunker(ragSettings.ChunkTokens, ragSettings.ChunkOverlapTokens));
builder.Services.AddSingleton<IngestionService>();
builder.Services.AddSingleton<LicensingGuideSearchPlugin>();
builder.Services.AddSingleton(sp => KernelPluginFactory.CreateFromObject(
    sp.GetRequiredService<LicensingGuideSearchPlugin>(), LicensingGuideSearchPlugin.PluginName));
builder.Services.AddSingleton<ChatSessionStore>();
builder.Services.AddScoped<RagChatService>();

var app = builder.Build();

// Index the PDF once at startup (skipped when the collection already holds the chunks).
using (var scope = app.Services.CreateScope())
{
    var ingestion = scope.ServiceProvider.GetRequiredService<IngestionService>();
    try
    {
        var result = await ingestion.IngestAsync(ragSettings.ForceReindexOnStartup);
        app.Logger.LogInformation("Ingestion finished: {Pages} pages, {Chunks} chunks, skipped={Skipped}", result.Pages, result.Chunks, result.Skipped);
    }
    catch (VectorStoreException ex)
    {
        app.Logger.LogCritical(ex,
            "Cannot reach Qdrant at {Host}:{Port}. Start it with 'docker compose up -d' and run the app again.",
            qdrantSettings.Host, qdrantSettings.GrpcPort);
        return 1;
    }
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", async (QdrantClient qdrant, CancellationToken ct) =>
{
    try
    {
        await qdrant.HealthAsync(ct);
        return Results.Ok(new { status = "ok", qdrant = "ok" });
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        return Results.Json(new { status = "degraded", qdrant = "unreachable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapPost("/api/chat", async (ChatRequest request, RagChatService chat, ILogger<RagChatService> logger, CancellationToken ct) =>
{
    if (ChatRequestValidator.Validate(request.SessionId, request.Message) is { } error)
    {
        return Results.BadRequest(new { error });
    }

    try
    {
        return Results.Ok(await chat.AskAsync(request.SessionId, request.Message, ct));
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        // Azure OpenAI or Qdrant failed. The turn is not saved to history, so the user can simply retry.
        logger.LogError(ex, "Chat turn failed");
        return Results.Problem(
            title: "The answer could not be generated",
            detail: "Azure OpenAI or the Qdrant vector store did not respond correctly. Check the server log and try again.",
            statusCode: StatusCodes.Status502BadGateway);
    }
});

app.MapGet("/api/sessions/{sessionId}", (string sessionId, ChatSessionStore sessions) =>
    sessions.TryGet(sessionId, out var session) && session is not null
        ? Results.Ok(session.History.Select(m => new { role = m.Role.Label, content = m.Content }))
        : Results.NotFound());

app.MapDelete("/api/sessions/{sessionId}", (string sessionId, ChatSessionStore sessions) =>
    sessions.Remove(sessionId) ? Results.NoContent() : Results.NotFound());

app.MapPost("/api/ingest", async (IngestionService ingestion, ILogger<IngestionService> logger, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await ingestion.IngestAsync(force: true, ct));
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        logger.LogError(ex, "Re-indexing failed");
        return Results.Problem(
            title: "Re-indexing failed",
            detail: "Azure OpenAI or the Qdrant vector store did not respond correctly. Check the server log and try again.",
            statusCode: StatusCodes.Status502BadGateway);
    }
});

app.Run();
return 0;

public sealed record ChatRequest(string? SessionId, string Message);

public partial class Program;
