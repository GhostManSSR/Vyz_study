using BookStore.Application.Models;
using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;

namespace BookStore.Application.Services;

public sealed class OrderService(IOrderRepository orders, IBookRepository books)
{
    public async Task CreateAsync(int bookId, string customerName, CancellationToken ct = default)
    {
        var book = await books.GetAsync(bookId, ct)
            ?? throw new InvalidOperationException("Книга не найдена.");
        await orders.AddAsync(new Order(book.Id, customerName, book.Price), ct);
    }

    public async Task<IReadOnlyList<OrderSummary>> ListRecentAsync(CancellationToken ct = default) =>
        (await orders.ListRecentAsync(30, ct)).Select(o => new OrderSummary(o.Id,
            o.Book.Title, o.CustomerName, o.UnitPrice, o.CreatedAtUtc)).ToList();
}
