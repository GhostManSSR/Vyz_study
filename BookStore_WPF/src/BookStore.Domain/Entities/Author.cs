namespace BookStore.Domain.Entities;

public sealed class Author
{
    private Author() { } // EF Core

    public Author(string name) => Rename(name);

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public ICollection<Book> Books { get; private set; } = new List<Book>();

    public void Rename(string name)
    {
        name = (name ?? string.Empty).Trim();
        if (name.Length is < 2 or > 120)
            throw new ArgumentException("Имя автора должно содержать от 2 до 120 символов.");
        Name = name;
    }
}
