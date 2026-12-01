using BookStore.Application.Models;
using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;

namespace BookStore.Application.Services;

public sealed class OrderService(IOrderRepository orders)
{
    public Task CreateAsync(int bookId, string customerName, int quantity,
        CancellationToken ct = default) => orders.ReserveAsync(bookId, customerName, quantity, ct);

    public Task FulfillAsync(int orderId, CancellationToken ct = default) =>
        orders.FulfillReservationAsync(orderId, ct);

    public Task CancelAsync(int orderId, CancellationToken ct = default) =>
        orders.CancelReservationAsync(orderId, ct);

    public async Task<IReadOnlyList<OrderSummary>> ListRecentAsync(CancellationToken ct = default) =>
        (await orders.ListRecentAsync(30, ct)).Select(o => new OrderSummary(o.Id,
            o.Book.Title, o.CustomerName, o.UnitPrice, o.Quantity, GetStatusText(o.Status),
            o.Status == OrderStatus.Reserved, o.CreatedAtUtc)).ToList();

    private static string GetStatusText(OrderStatus status) => status switch
    {
        OrderStatus.Reserved => "Зарезервирован",
        OrderStatus.Fulfilled => "Выполнен",
        OrderStatus.Cancelled => "Отменён",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Неизвестный статус заказа.")
    };
}
