namespace BookStore.Domain.Entities;

public enum OrderStatus
{
    Reserved,
    Fulfilled,
    Cancelled
}

public sealed class Order
{
    private Order() { } // EF Core

    public Order(int bookId, string customerName, decimal unitPrice, int quantity = 1)
    {
        customerName = (customerName ?? string.Empty).Trim();
        if (bookId <= 0) throw new ArgumentException("Книга не выбрана.");
        if (customerName.Length is < 2 or > 80)
            throw new ArgumentException("Имя покупателя должно содержать от 2 до 80 символов.");
        if (unitPrice <= 0) throw new ArgumentException("Неверная цена книги.");
        if (quantity is < 1 or > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Количество должно быть от 1 до 1 000 000.");
        BookId = bookId;
        CustomerName = customerName;
        UnitPrice = unitPrice;
        Quantity = quantity;
        Status = OrderStatus.Reserved;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int BookId { get; private set; }
    public Book Book { get; private set; } = null!;
    public string CustomerName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public void MarkFulfilled()
    {
        EnsureReserved();
        Status = OrderStatus.Fulfilled;
    }

    public void MarkCancelled()
    {
        EnsureReserved();
        Status = OrderStatus.Cancelled;
    }

    private void EnsureReserved()
    {
        if (Status != OrderStatus.Reserved)
            throw new InvalidOperationException("Можно изменить только активный резерв.");
    }
}
