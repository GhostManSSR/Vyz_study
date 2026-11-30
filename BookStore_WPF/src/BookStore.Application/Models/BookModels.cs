namespace BookStore.Application.Models;

public sealed record BookSummary(int Id, string Title, string Author, decimal Price,
    string Description, bool HasContent);

public sealed record BookDetails(int Id, string Title, int AuthorId, string Author, decimal Price,
    string Description, string Content);

public sealed record AuthorSummary(int Id, string Name);

public sealed record OrderSummary(int Id, string BookTitle, string CustomerName,
    decimal UnitPrice, DateTime CreatedAtUtc);

public sealed record ParsedBook(string SourceFile, string Title, string Author,
    decimal Price, string Content);

public sealed record ImportReport(int Files, int Imported, int Skipped, int Errors,
    IReadOnlyList<string> ErrorMessages);
