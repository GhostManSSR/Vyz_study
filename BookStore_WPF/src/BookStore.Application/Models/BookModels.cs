namespace BookStore.Application.Models;

public sealed record BookSummary(int Id, string Title, string Author, decimal Price,
    string Description, string Annotation, int StockQuantity, int ReservedQuantity,
    int AvailableQuantity, bool HasContent);

public sealed record BookDetails(int Id, string Title, int AuthorId, string Author, decimal Price,
    string Description, string Annotation, string Content);

public sealed record BookPage(IReadOnlyList<BookSummary> Books, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public sealed record AuthorSummary(int Id, string Name);

public sealed record OrderSummary(int Id, string BookTitle, string CustomerName,
    decimal UnitPrice, int Quantity, string Status, bool IsReserved, DateTime CreatedAtUtc);

public sealed record ParsedBook(string SourceFile, string Title, string Author,
    decimal Price, string Annotation, IReadOnlyList<string> Pages);

public sealed record ImportReport(int Files, int Imported, int Skipped, int Errors,
    IReadOnlyList<string> ErrorMessages);
