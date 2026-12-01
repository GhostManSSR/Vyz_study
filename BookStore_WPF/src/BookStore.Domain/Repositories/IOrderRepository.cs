using BookStore.Domain.Entities;

namespace BookStore.Domain.Repositories;

public interface IOrderRepository
{
    Task<IReadOnlyList<Order>> ListRecentAsync(int limit, CancellationToken cancellationToken = default);
    Task<bool> HasOrdersForBookAsync(int bookId, CancellationToken cancellationToken = default);
    Task<Order> ReserveAsync(int bookId, string customerName, int quantity,
        CancellationToken cancellationToken = default);
    Task FulfillReservationAsync(int orderId, CancellationToken cancellationToken = default);
    Task CancelReservationAsync(int orderId, CancellationToken cancellationToken = default);
}
