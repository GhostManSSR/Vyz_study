using System.Globalization;
using System.Text;
using System.Text.Json;
using BookStore.Domain.Repositories;

namespace BookStore.Application.Services;

public sealed class BookExportService(IBookRepository books)
{
    public async Task<string> ExportAsync(string format, string? query, decimal? minPrice,
        decimal? maxPrice, CancellationToken ct = default)
    {
        var records = await books.ListAsync(query, minPrice, maxPrice, ct);
        var exportBooks = records.Select(book => new ExportBook(book.Id, book.Title,
            book.Author.Name, book.Price, book.Description,
            string.IsNullOrWhiteSpace(book.Annotation)
                ? BookAnnotation.FromContent(book.Content) : book.Annotation,
            BookReadingPreview.FirstPages(
                book.Content.Split('\f', StringSplitOptions.RemoveEmptyEntries)))).ToArray();

        return format.ToLowerInvariant() switch
        {
            "json" => JsonSerializer.Serialize(exportBooks, new JsonSerializerOptions
            {
                WriteIndented = true
            }),
            "csv" => ToCsv(exportBooks),
            "txt" => ToText(exportBooks),
            _ => throw new ArgumentException("Поддерживаются форматы JSON, CSV и TXT.", nameof(format))
        };
    }

    private static string ToCsv(IEnumerable<ExportBook> books)
    {
        var output = new StringBuilder();
        output.AppendLine("Id,Title,Author,Price,Description,Annotation,Pages");
        foreach (var book in books)
        {
            output.AppendLine(string.Join(",", new[]
            {
                book.Id.ToString(CultureInfo.InvariantCulture), book.Title, book.Author,
                book.Price.ToString("0.00", CultureInfo.InvariantCulture), book.Description,
                book.Annotation, string.Join("\n=== PAGE ===\n", book.Pages)
            }.Select(EscapeCsv)));
        }
        return output.ToString();
    }

    private static string EscapeCsv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    private static string ToText(IEnumerable<ExportBook> books)
    {
        var output = new StringBuilder();
        foreach (var book in books)
        {
            output.AppendLine($"Title: {book.Title}");
            output.AppendLine($"Author: {book.Author}");
            output.AppendLine($"Price: {book.Price.ToString("0.00", CultureInfo.InvariantCulture)}");
            output.AppendLine($"Annotation: {book.Annotation}");
            output.AppendLine("---");
            output.AppendLine(string.Join("\n=== PAGE ===\n", book.Pages));
            output.AppendLine();
        }
        return output.ToString();
    }

    private sealed record ExportBook(int Id, string Title, string Author, decimal Price,
        string Description, string Annotation, IReadOnlyList<string> Pages);
}
