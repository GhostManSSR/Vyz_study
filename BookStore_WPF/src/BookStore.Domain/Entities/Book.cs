namespace BookStore.Domain.Entities;

public sealed class Book
{
    private Book() { } // EF Core

    public Book(string title, int authorId, decimal price, string? description,
        string content = "", string? sourceFile = null, string? annotation = null,
        int stockQuantity = 10)
    {
        UpdateDetails(title, authorId, price, description);
        SetContent(content);
        SetAnnotation(annotation);
        SetStockQuantity(stockQuantity);
        if (sourceFile is { Length: > 260 })
            throw new ArgumentException("Слишком длинное имя исходного файла.");
        SourceFile = sourceFile;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string Annotation { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? SourceFile { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public int StockQuantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public int AvailableQuantity => StockQuantity - ReservedQuantity;
    public int AuthorId { get; private set; }
    public Author Author { get; private set; } = null!;
    public ICollection<Order> Orders { get; private set; } = new List<Order>();

    public void UpdateDetails(string title, int authorId, decimal price, string? description)
    {
        title = (title ?? string.Empty).Trim();
        description = (description ?? string.Empty).Trim();
        if (title.Length is < 1 or > 200)
            throw new ArgumentException("Название книги должно содержать от 1 до 200 символов.");
        if (authorId <= 0)
            throw new ArgumentException("Выберите автора.");
        if (price <= 0 || price > 99_999_999.99m || decimal.Round(price, 2) != price)
            throw new ArgumentException("Цена должна быть положительной, максимум с двумя знаками после запятой.");
        if (description.Length > 800)
            throw new ArgumentException("Описание должно быть не длиннее 800 символов.");
        Title = title;
        AuthorId = authorId;
        Price = price;
        Description = description;
    }

    public void SetContent(string content)
    {
        if ((content ?? string.Empty).Length > 1_000_000)
            throw new ArgumentException("Содержимое книги не должно превышать 1 000 000 символов.");
        Content = content ?? string.Empty;
    }

    public void SetAnnotation(string? annotation)
    {
        annotation = (annotation ?? string.Empty).Trim();
        if (annotation.Length > 5000)
            throw new ArgumentException("Аннотация не должна превышать 5000 символов.");
        Annotation = annotation;
    }

    public void SetStockQuantity(int quantity)
    {
        if (quantity is < 0 or > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Остаток должен быть от 0 до 1 000 000.");
        if (quantity < ReservedQuantity)
            throw new InvalidOperationException("Нельзя установить остаток ниже уже зарезервированного количества.");
        StockQuantity = quantity;
    }

    public void ReserveStock(int quantity)
    {
        ValidateReservationQuantity(quantity);
        if (quantity > AvailableQuantity)
            throw new InvalidOperationException($"Недостаточно книг в наличии. Доступно: {AvailableQuantity}.");
        ReservedQuantity += quantity;
    }

    public void CancelReservedStock(int quantity)
    {
        ValidateReservationQuantity(quantity);
        if (quantity > ReservedQuantity)
            throw new InvalidOperationException("Количество резерва книги меньше отменяемого.");
        ReservedQuantity -= quantity;
    }

    public void FulfillReservedStock(int quantity)
    {
        ValidateReservationQuantity(quantity);
        if (quantity > ReservedQuantity || quantity > StockQuantity)
            throw new InvalidOperationException("Зарезервированного остатка недостаточно для выполнения заказа.");
        ReservedQuantity -= quantity;
        StockQuantity -= quantity;
    }

    private static void ValidateReservationQuantity(int quantity)
    {
        if (quantity is < 1 or > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Количество должно быть от 1 до 1 000 000.");
    }
}
