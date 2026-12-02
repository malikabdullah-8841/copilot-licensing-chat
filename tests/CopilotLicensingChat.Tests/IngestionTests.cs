using CopilotLicensingChat.Api.Ingestion;
using CopilotLicensingChat.Api.Retrieval;

namespace CopilotLicensingChat.Tests;

public class IngestionTests
{
    private static string PdfPath => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "Microsoft-Copilot-Studio-Licensing-Guide.pdf"));

    [Fact]
    public void Loads_every_page_of_the_licensing_guide_with_text()
    {
        var pages = new PdfDocumentLoader().Load(PdfPath);

        Assert.True(pages.Count >= 15, $"expected most of the 19 pages to have text, got {pages.Count}");
        Assert.All(pages, p => Assert.False(string.IsNullOrWhiteSpace(p.Text)));
        Assert.Contains(pages, p => p.Text.Contains("Copilot Credit", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Chunks_keep_page_numbers_and_stay_within_size()
    {
        var pages = new PdfDocumentLoader().Load(PdfPath);
        var chunks = new DocumentChunker(chunkTokens: 350, overlapTokens: 60).Split(pages);

        Assert.True(chunks.Count > pages.Count, "long pages should be split into several chunks");
        Assert.All(chunks, c => Assert.InRange(c.PageNumber, 1, 19));
        // TextChunker counts roughly 4 characters per token; allow headroom for long words and tables.
        Assert.All(chunks, c => Assert.True(c.Text.Length < 350 * 4 * 2, $"chunk p{c.PageNumber}#{c.ChunkIndex} is {c.Text.Length} chars"));
        Assert.Equal(chunks.Count, chunks.Select(c => DocumentChunkRecord.MakeId(c.PageNumber, c.ChunkIndex)).Distinct().Count());
    }

    [Fact]
    public void Normalize_collapses_extra_spaces_and_blank_lines()
    {
        var text = PdfDocumentLoader.Normalize("A   B\r\n\r\n\r\n  C");
        Assert.Equal("A B\n\nC", text);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    [InlineData(100, -1)]
    public void Chunker_rejects_bad_settings(int size, int overlap)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DocumentChunker(size, overlap));
    }
}
