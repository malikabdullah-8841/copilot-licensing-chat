using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace CopilotLicensingChat.Api.Ingestion;

/// <summary>Text of one PDF page. Page numbers start at 1 so they can be cited as-is.</summary>
public sealed record PageText(int PageNumber, string Text);

public interface IDocumentLoader
{
    IReadOnlyList<PageText> Load(string path);
}

/// <summary>Extracts text page by page with PdfPig, keeping reading order.</summary>
public sealed partial class PdfDocumentLoader : IDocumentLoader
{
    public IReadOnlyList<PageText> Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Source PDF not found at '{path}'. Check Rag:DocumentPath.", path);
        }

        using var document = PdfDocument.Open(path);
        var pages = new List<PageText>(document.NumberOfPages);
        foreach (var page in document.GetPages())
        {
            // ContentOrderTextExtractor keeps lines and paragraphs in reading order,
            // which matters for tables and two-column layouts in the licensing guide.
            var text = Normalize(ContentOrderTextExtractor.GetText(page));
            if (!string.IsNullOrWhiteSpace(text))
            {
                pages.Add(new PageText(page.Number, text));
            }
        }

        return pages;
    }

    internal static string Normalize(string text)
    {
        var withoutCarriageReturns = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var collapsedSpaces = MultipleSpaces().Replace(withoutCarriageReturns, " ");
        var trimmedLines = string.Join('\n', collapsedSpaces.Split('\n').Select(line => line.Trim()));
        var collapsedBlankLines = MultipleBlankLines().Replace(trimmedLines, "\n\n");
        return collapsedBlankLines.Trim();
    }

    [GeneratedRegex(@"[ \t ]{2,}")]
    private static partial Regex MultipleSpaces();

    [GeneratedRegex(@"\n\s*\n+")]
    private static partial Regex MultipleBlankLines();
}
