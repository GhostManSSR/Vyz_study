using BookStore.Application.Services;
using BookStore.Domain.Entities;
using System.Text;

var parser = new BookTextParser();
int passed = 0;

void Check(string name, Action action)
{
    try
    {
        action();
        Console.WriteLine($"[PASS] {name}");
        passed++;
    }
    catch (Exception error)
    {
        Console.Error.WriteLine($"[FAIL] {name}: {error.Message}");
        Environment.ExitCode = 1;
    }
}

void MustThrow<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new InvalidOperationException($"Ожидалось исключение {typeof(T).Name}");
}

const string validText = "Title: Test book\nAuthor: Jane Doe\nPrice: 12.50\n---\nA story begins here.";

Check("TXT parser extracts metadata and text", () =>
{
    var record = parser.Parse(validText, "book.txt");
    if (record.Title != "Test book" || record.Author != "Jane Doe" ||
        record.Price != 12.50m || record.Pages.Count != 1 ||
        !record.Pages[0].Contains("begins") || !record.Annotation.Contains("A story"))
        throw new InvalidOperationException("Неверные значения после парсинга.");
});

Check("TXT parser preserves explicit annotation and separates pages", () =>
{
    const string text = "Title: Test book\nAuthor: Jane Doe\nPrice: 12.50\n" +
                        "Annotation: A short summary.\n---\nFirst page.\n=== PAGE ===\nSecond page.";
    var record = parser.Parse(text, "book.txt");
    if (record.Annotation != "A short summary." || record.Pages.Count != 2 ||
        record.Pages[1] != "Second page.")
        throw new InvalidOperationException("Аннотация или страницы разобраны неверно.");
});

Check("Bundled public-domain books parse into multiple pages", () =>
{
    string directory = Path.Combine(AppContext.BaseDirectory, "books");
    string[] paths = Directory.GetFiles(directory, "*.txt");
    if (paths.Length != 5)
        throw new InvalidOperationException($"Ожидалось 5 TXT-книг, найдено {paths.Length}.");

    foreach (string path in paths)
    {
        var parsed = parser.Parse(File.ReadAllText(path, Encoding.UTF8), Path.GetFileName(path));
        if (parsed.Pages.Count < 3 || string.IsNullOrWhiteSpace(parsed.Annotation))
            throw new InvalidOperationException($"Книга {Path.GetFileName(path)} не содержит страниц или аннотации.");
        if (new FileInfo(path).Length >= 512 * 1024)
            throw new InvalidOperationException($"Книга {Path.GetFileName(path)} превышает лимит импорта.");
    }
});

Check("Reading preview exposes no more than the first three pages", () =>
{
    string[] preview = BookReadingPreview.FirstPages(["page 1", "page 2", "page 3", "page 4"]);
    if (preview.Length != 3 || preview[0] != "page 1" || preview[2] != "page 3")
        throw new InvalidOperationException("Превью книги вышло за пределы первых трёх страниц.");
});

Check("TXT parser rejects missing header", () =>
    MustThrow<FormatException>(() => parser.Parse("Some text", "bad.txt")));

Check("TXT parser rejects invalid numeric price", () =>
    MustThrow<FormatException>(() => parser.Parse(
        validText.Replace("12.50", "twelve"), "bad.txt")));

Check("Book validates price", () =>
    MustThrow<ArgumentException>(() => new Book("Title", 1, -5m, "")));

Check("Book can change title but keeps its content", () =>
{
    var book = new Book("First", 1, 10m, "", "Saved story");
    book.UpdateDetails("Second", 2, 20m, "Updated");
    if (book.Title != "Second" || book.AuthorId != 2 || book.Content != "Saved story")
        throw new InvalidOperationException("Изменение описания потеряло текст книги.");
});

Check("Book reservations enforce availability and fulfillment reduces stock", () =>
{
    var book = new Book("Stocked book", 1, 10m, "", stockQuantity: 4);
    book.ReserveStock(3);
    if (book.AvailableQuantity != 1 || book.ReservedQuantity != 3)
        throw new InvalidOperationException("Резерв не уменьшил доступный остаток.");
    MustThrow<InvalidOperationException>(() => book.SetStockQuantity(2));
    MustThrow<InvalidOperationException>(() => book.ReserveStock(2));
    book.CancelReservedStock(1);
    book.FulfillReservedStock(2);
    if (book.StockQuantity != 2 || book.ReservedQuantity != 0 || book.AvailableQuantity != 2)
        throw new InvalidOperationException("Отмена или выполнение резерва неверно изменили остаток.");
});

Check("Order records price at purchase time", () =>
{
    var order = new Order(3, "Ivan", 150m, 2);
    if (order.UnitPrice != 150m || order.Quantity != 2 ||
        order.Status != OrderStatus.Reserved || order.CreatedAtUtc.Kind != DateTimeKind.Utc)
        throw new InvalidOperationException("Заказ не содержит цену, количество, резерв или дату.");
    order.MarkFulfilled();
    MustThrow<InvalidOperationException>(order.MarkCancelled);
});

Check("Author validates name", () =>
    MustThrow<ArgumentException>(() => new Author(" ")));

Console.WriteLine($"Passed: {passed}/11");
