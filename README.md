# Copilot Studio Licensing Chat

A multi-turn chatbot that answers questions about the **Microsoft Copilot Studio Licensing Guide** using Retrieval-Augmented Generation, built with **.NET 8**, **ASP.NET Core Minimal API**, **Semantic Kernel**, a local **Qdrant** vector store and **Azure OpenAI**.

- The PDF is loaded and split in C#, embedded with an Azure OpenAI embedding deployment and stored in Qdrant.
- Every question goes through Semantic Kernel: a prompt function rewrites follow-ups into a standalone query, a kernel plugin retrieves passages from Qdrant, and the chat model answers from those passages with page citations.
- Conversation history is kept in memory per session, so follow-ups like "based on your answer to question 5..." or "what was my first question?" work.
- Azure OpenAI is the only cloud dependency. Qdrant, the API and the UI all run on localhost.

## Architecture

```
PDF ──PdfPig──► pages ──SK TextChunker──► chunks ──Azure OpenAI embeddings──► Qdrant (local)
                                                                                 │
POST /api/chat ─► RagChatService (Semantic Kernel)                               │
                   1. CondenseQuestion prompt function (uses chat history)       │
                   2. LicensingGuide.Search plugin (question + rewrite) ─ search ┘
                   3. IChatCompletionService (Azure OpenAI) with system rules,
                      last N turns and the numbered passages ─► answer + [p. N] citations
                   4. question + answer appended to the session's ChatHistory
```

| Folder | What it holds |
|---|---|
| `src/CopilotLicensingChat.Api/Configuration` | Typed options for Azure OpenAI, Qdrant and RAG settings |
| `src/CopilotLicensingChat.Api/Ingestion` | PDF loader (PdfPig), chunker (SK `TextChunker`), ingestion into Qdrant |
| `src/CopilotLicensingChat.Api/Retrieval` | Qdrant record schema and the `LicensingGuide` Semantic Kernel plugin (the retriever) |
| `src/CopilotLicensingChat.Api/Chat` | Prompts, in-memory session store, the RAG chat orchestration |
| `src/CopilotLicensingChat.Api/wwwroot` | A small chat page for manual testing |
| `tests/CopilotLicensingChat.Tests` | Unit tests for loading, chunking, prompts and sessions |
| `data/` | The licensing guide PDF provided with the assignment |

## Prerequisites

- .NET 8 SDK
- Docker (for Qdrant), or the native Qdrant binary
- An Azure OpenAI resource with two deployments:
  - a chat model, for example `gpt-4o-mini` or `gpt-4.1-mini`
  - an embedding model, for example `text-embedding-3-small` (1536 dimensions)

## 1. Start Qdrant

```bash
docker compose up -d
```

This starts Qdrant on `localhost:6333` (REST and dashboard at http://localhost:6333/dashboard) and `localhost:6334` (gRPC, used by the app). Data is kept in a Docker volume.

Without Docker you can run the official binary from the Qdrant releases page; it listens on the same ports.

## 2. Configure Azure OpenAI (no secrets in the repo)

Settings live in `appsettings.json` with empty values. Fill them with **user secrets** (stored outside the project) or **environment variables**. Nothing secret is committed.

User secrets:

```bash
cd src/CopilotLicensingChat.Api
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://<your-resource>.openai.azure.com/"
dotnet user-secrets set "AzureOpenAI:ChatDeployment" "<chat-deployment-name>"
dotnet user-secrets set "AzureOpenAI:EmbeddingDeployment" "<embedding-deployment-name>"
dotnet user-secrets set "AzureOpenAI:ApiKey" "<api-key>"
```

Or environment variables:

```bash
export AzureOpenAI__Endpoint="https://<your-resource>.openai.azure.com/"
export AzureOpenAI__ChatDeployment="<chat-deployment-name>"
export AzureOpenAI__EmbeddingDeployment="<embedding-deployment-name>"
export AzureOpenAI__ApiKey="<api-key>"
```

User secrets are loaded in the `Development` environment, which the `http` launch profile sets when you use `dotnet run`. If you start the app another way, set `ASPNETCORE_ENVIRONMENT=Development` or use the environment variables.

If `ApiKey` is left empty, the app signs in with `DefaultAzureCredential` (for example after `az login`), which needs the *Cognitive Services OpenAI User* role on the resource. If your embedding deployment is not 1536-dimensional (for example `text-embedding-3-large`), also set `AzureOpenAI:EmbeddingDimensions`.

## 3. Run

```bash
dotnet run --project src/CopilotLicensingChat.Api
```

On first start the app reads the PDF, chunks it, embeds the chunks and stores them in Qdrant (a few seconds). Later starts reuse the collection; set `Rag:ForceReindexOnStartup=true` or call `POST /api/ingest` to rebuild it.

- Chat UI: http://localhost:5080
- Health: http://localhost:5080/health (also checks that Qdrant is reachable; returns 503 if it is not)

If Qdrant is not running when the app starts, it stops with a clear message telling you to start Qdrant first.

## API

`POST /api/chat`

```bash
curl -s localhost:5080/api/chat -H "content-type: application/json" \
  -d '{"message":"What is a Copilot Credit?"}'
```

Send the returned `sessionId` with the next message to continue the same conversation:

```bash
curl -s localhost:5080/api/chat -H "content-type: application/json" \
  -d '{"sessionId":"<id from the first reply>","message":"And how much does a credit pack cost?"}'
```

Response:

```json
{
  "sessionId": "8f2c...",
  "question": "And how much does a credit pack cost?",
  "searchQuery": "Copilot Studio Copilot Credit pack price",
  "answer": "... [p. 6]",
  "sources": [ { "page": 6, "score": 0.81, "excerpt": "..." } ]
}
```

Other endpoints: `GET /api/sessions/{id}` (history), `DELETE /api/sessions/{id}` (forget a session), `POST /api/ingest` (re-index the PDF).

Errors:
- `400` with `{"error": "..."}` when `message` is missing, empty or longer than 4,000 characters, or `sessionId` is not 1 to 64 letters, digits, `-` or `_`. An unknown `sessionId` starts a new conversation with that id.
- `502` with a problem-details body when Azure OpenAI or Qdrant fails. A failed turn is not saved to the history, so the same question can simply be sent again.

## Design choices

**Chunking.** Each page is split on its own with Semantic Kernel's `TextChunker`: first into lines, then into paragraph-sized chunks of about 350 tokens with about 60 tokens of overlap.
- Splitting per page keeps an exact page number on every chunk, so answers can cite `[p. N]`.
- About 350 tokens is large enough to hold a full licensing rule or a small pricing table, and small enough that the top 8 chunks stay focused and cheap to send.
- The overlap keeps a sentence that falls on a chunk boundary visible in both chunks.
- PdfPig's `ContentOrderTextExtractor` keeps reading order, which matters for the tables in this guide.

**Retrieval.** Cosine similarity in Qdrant with a minimum score of 0.25. Each turn searches twice, once with the user's own words and once with the rewritten query, and keeps the 8 best chunks from both. The user's wording keeps exact terms such as "credit pack"; the rewrite adds context from earlier turns. Chunks are passed to the model in document order. Point ids are derived from page and chunk number, so re-indexing overwrites instead of duplicating.

**Follow-up questions.** Before retrieval, a Semantic Kernel prompt function rewrites the latest message into a standalone query using the conversation (for example "compare that with credit packs" becomes "pay-as-you-go meter vs Copilot Credit pack flexibility and cost"). Questions about the conversation itself are left unchanged and answered from history.

**Memory.** Each session has a Semantic Kernel `ChatHistory` in memory. Only the user's question and the assistant's answer are stored; retrieved passages are added fresh for each turn, which keeps the history small. The last 40 messages are sent with each new question, and the opening exchange is always kept, so a question like "what was my first question?" still works in a long conversation.

**Package versions.** The Semantic Kernel Qdrant connector is still a preview package, and its latest release is `1.74.0-preview`. Semantic Kernel and the Azure OpenAI connector are pinned to `1.74.0` so all three use the same `Microsoft.Extensions.VectorData` version. Newer Semantic Kernel releases pull in a VectorData version that the Qdrant connector cannot load.

**Grounding.** The system prompt tells the model to answer only from the numbered passages, cite pages, use plain bullet points instead of tables (the UI shows answers as plain text), and say "The licensing guide does not cover this." when the passages do not contain the answer. Temperature is 0.

## Tests

```bash
dotnet test
```

The tests cover PDF loading, chunk sizes and page numbers on the real PDF, prompt building, the session store, the conversation window and request validation. They do not call Azure.

## Assessment deliverables

- `assessment_answers.md`: the seven assessment questions and the answers produced by this chatbot in one session.
- `docs/chatbot-screenshot.png` and `docs/chatbot-recording.mp4`: the chatbot running locally and answering the seven questions in that session.
