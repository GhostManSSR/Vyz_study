namespace BookStore.Domain.Entities;

public sealed class Order
{
    private Order() { } // EF Core

    public Order(int bookId, string customerName, decimal unitPrice)
    {
        customerName = (customerName ?? string.Empty).Trim();
        if (bookId <= 0) throw new ArgumentException("Книга не выбрана.");
        if (customerName.Length is < 2 or > 80)
            throw new ArgumentException("Имя покупателя должно содержать от 2 до 80 символов.");
        if (unitPrice <= 0) throw new ArgumentException("Неверная цена книги.");
        BookId = bookId;
        CustomerName = customerName;
        UnitPrice = unitPrice;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int BookId { get; private set; }
    public Book Book { get; private set; } = null!;
    public string CustomerName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
}
