using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;
using BookStore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Infrastructure.Repositories;

public sealed class EfOrderRepository(BookStoreDbContext db) : IOrderRepository
{
    public async Task<IReadOnlyList<Order>> ListRecentAsync(int limit, CancellationToken ct = default) =>
        await db.Orders.AsNoTracking().Include(o => o.Book)
            .OrderByDescending(o => o.CreatedAtUtc).ThenByDescending(o => o.Id)
            .Take(limit).ToListAsync(ct);

    public Task<bool> HasOrdersForBookAsync(int bookId, CancellationToken ct = default) =>
        db.Orders.AnyAsync(o => o.BookId == bookId, ct);

    public async Task<Order> ReserveAsync(int bookId, string customerName, int quantity,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var book = await db.Books
            .FromSqlInterpolated($"SELECT * FROM books WHERE id = {bookId} FOR UPDATE")
            .SingleOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Книга не найдена.");

        book.ReserveStock(quantity);
        var order = new Order(book.Id, customerName, book.Price, quantity);
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return order;
    }

    public Task FulfillReservationAsync(int orderId, CancellationToken ct = default) =>
        ChangeReservationAsync(orderId, fulfill: true, ct);

    public Task CancelReservationAsync(int orderId, CancellationToken ct = default) =>
        ChangeReservationAsync(orderId, fulfill: false, ct);

    private async Task ChangeReservationAsync(int orderId, bool fulfill, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var order = await db.Orders
            .FromSqlInterpolated($"SELECT * FROM orders WHERE id = {orderId} FOR UPDATE")
            .SingleOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Заказ не найден.");
        var book = await db.Books
            .FromSqlInterpolated($"SELECT * FROM books WHERE id = {order.BookId} FOR UPDATE")
            .SingleOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Книга заказа не найдена.");

        if (fulfill)
        {
            order.MarkFulfilled();
            book.FulfillReservedStock(order.Quantity);
        }
        else
        {
            order.MarkCancelled();
            book.CancelReservedStock(order.Quantity);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
