using BookStore.Application.Models;
using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;

namespace BookStore.Application.Services;

public sealed class BookService(IBookRepository books, IAuthorRepository authors,
    IOrderRepository orders)
{
    public async Task<IReadOnlyList<BookSummary>> ListAsync(string? query = null,
        CancellationToken ct = default) =>
        (await books.ListAsync(query, ct)).Select(b => new BookSummary(b.Id, b.Title,
            b.Author.Name, b.Price, b.Description, !string.IsNullOrWhiteSpace(b.Content))).ToList();

    public async Task<BookDetails?> GetAsync(int id, CancellationToken ct = default)
    {
        var book = await books.GetAsync(id, ct);
        return book is null ? null : new BookDetails(book.Id, book.Title, book.AuthorId, book.Author.Name,
            book.Price, book.Description, book.Content);
    }

    public async Task CreateAsync(string title, int authorId, decimal price,
        string? description, CancellationToken ct = default)
    {
        if (await authors.GetAsync(authorId, ct) is null)
            throw new ArgumentException("Указанный автор не найден.");
        await books.AddAsync(new Book(title, authorId, price, description), ct);
    }

    public async Task UpdateAsync(int id, string title, int authorId, decimal price,
        string? description, CancellationToken ct = default)
    {
        var book = await books.GetAsync(id, ct)
            ?? throw new InvalidOperationException("Книга не найдена.");
        if (await authors.GetAsync(authorId, ct) is null)
            throw new ArgumentException("Указанный автор не найден.");
        book.UpdateDetails(title, authorId, price, description);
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
}
