using BookStore.Application.Models;
using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;

namespace BookStore.Application.Services;

public sealed class BookService(IBookRepository books, IAuthorRepository authors,
    IOrderRepository orders)
{
    public async Task<IReadOnlyList<BookSummary>> ListAsync(string? query = null,
        decimal? minPrice = null, decimal? maxPrice = null,
        CancellationToken ct = default) =>
        (await books.ListAsync(query, minPrice, maxPrice, ct)).Select(ToSummary).ToList();

    public async Task<BookPage> ListPageAsync(string? query, decimal? minPrice, decimal? maxPrice,
        int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if (pageSize is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(pageSize));

        var result = await books.ListPageAsync(query, minPrice, maxPrice, page, pageSize, ct);
        return new BookPage(result.Books.Select(ToSummary).ToList(),
            page, pageSize, result.TotalCount);
    }

    public async Task<BookDetails?> GetAsync(int id, CancellationToken ct = default)
    {
        var book = await books.GetAsync(id, ct);
        return book is null ? null : new BookDetails(book.Id, book.Title, book.AuthorId, book.Author.Name,
            book.Price, book.Description,
            string.IsNullOrWhiteSpace(book.Annotation)
                ? BookAnnotation.FromContent(book.Content) : book.Annotation,
            book.Content);
    }

    public async Task CreateAsync(string title, int authorId, decimal price,
        string? annotation, int stockQuantity, CancellationToken ct = default)
    {
        if (await authors.GetAsync(authorId, ct) is null)
            throw new ArgumentException("Указанный автор не найден.");
        var book = new Book(title, authorId, price, string.Empty,
            annotation: annotation, stockQuantity: stockQuantity);
        if (await books.HasTitleForAuthorAsync(book.Title, authorId, cancellationToken: ct))
            throw new ArgumentException("У этого автора уже есть книга с таким названием.");
        await books.AddAsync(book, ct);
    }

    public async Task UpdateAsync(int id, string title, int authorId, decimal price,
        string? annotation, int stockQuantity, CancellationToken ct = default)
    {
        var book = await books.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Книга не найдена.");
        if (await authors.GetAsync(authorId, ct) is null)
            throw new ArgumentException("Указанный автор не найден.");
        if (await books.HasTitleForAuthorAsync(title, authorId, id, ct))
            throw new ArgumentException("У этого автора уже есть книга с таким названием.");
        book.UpdateDetails(title, authorId, price, book.Description);
        book.SetAnnotation(annotation);
        book.SetStockQuantity(stockQuantity);
        await books.UpdateAsync(book, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var book = await books.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Книга не найдена.");
        if (await orders.HasOrdersForBookAsync(id, ct))
            throw new InvalidOperationException("Нельзя удалить книгу, по которой уже есть заказы.");
        await books.DeleteAsync(book, ct);
    }

    private static BookSummary ToSummary(Book book) => new(book.Id, book.Title,
        book.Author.Name, book.Price, book.Description,
        string.IsNullOrWhiteSpace(book.Annotation) ? BookAnnotation.FromContent(book.Content) : book.Annotation,
        book.StockQuantity, book.ReservedQuantity, book.AvailableQuantity,
        !string.IsNullOrWhiteSpace(book.Content));
}
