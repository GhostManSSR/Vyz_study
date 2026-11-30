using BookStore.Application.Services;
using BookStore.Domain.Entities;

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
        record.Price != 12.50m || !record.Content.Contains("begins"))
        throw new InvalidOperationException("Неверные значения после парсинга.");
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

Check("Order records price at purchase time", () =>
{
    var order = new Order(3, "Ivan", 150m);
    if (order.UnitPrice != 150m || order.CreatedAtUtc.Kind != DateTimeKind.Utc)
        throw new InvalidOperationException("Заказ не содержит цену или дату.");
});

Check("Author validates name", () =>
    MustThrow<ArgumentException>(() => new Author(" ")));

Console.WriteLine($"Passed: {passed}/7");
