using BookStore.Domain.Entities;

namespace BookStore.Domain.Repositories;

public interface IOrderRepository
{
    Task<IReadOnlyList<Order>> ListRecentAsync(int limit, CancellationToken cancellationToken = default);
    Task<bool> HasOrdersForBookAsync(int bookId, CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
