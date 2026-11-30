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

    public async Task AddAsync(Order order, CancellationToken ct = default)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
    }
}
