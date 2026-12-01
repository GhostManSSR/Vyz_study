using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;
using BookStore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Infrastructure.Repositories;

public sealed class EfBookRepository(BookStoreDbContext db) : IBookRepository
{
    public async Task<IReadOnlyList<Book>> ListAsync(string? query, decimal? minPrice,
        decimal? maxPrice, CancellationToken ct = default)
    {
        var books = ApplyFilters(db.Books.AsNoTracking().Include(b => b.Author), query, minPrice, maxPrice);
        return await books.OrderBy(b => b.Title).ToListAsync(ct);
    }

    public async Task<(IReadOnlyList<Book> Books, int TotalCount)> ListPageAsync(string? query,
        decimal? minPrice, decimal? maxPrice, int page, int pageSize, CancellationToken ct = default)
    {
        var books = ApplyFilters(db.Books.AsNoTracking().Include(b => b.Author), query, minPrice, maxPrice);
        int totalCount = await books.CountAsync(ct);
        var items = await books.OrderBy(b => b.Title).ThenBy(b => b.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, totalCount);
    }

    private static IQueryable<Book> ApplyFilters(IQueryable<Book> books, string? query,
        decimal? minPrice, decimal? maxPrice)
    {
        if (!string.IsNullOrWhiteSpace(query))
        {
            string term = query.Trim().ToLower();
            books = books.Where(b => b.Title.ToLower().Contains(term) ||
                b.Author.Name.ToLower().Contains(term));
        }
        if (minPrice.HasValue) books = books.Where(b => b.Price >= minPrice.Value);
        if (maxPrice.HasValue) books = books.Where(b => b.Price <= maxPrice.Value);
        return books;
    }

    public Task<Book?> GetAsync(int id, CancellationToken ct = default) =>
        db.Books.Include(b => b.Author).FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task<bool> HasTitleForAuthorAsync(string title, int authorId,
        int? excludingBookId = null, CancellationToken ct = default)
    {
        string normalizedTitle = title.Trim().ToLower();
        var matches = db.Books.Where(b => b.AuthorId == authorId &&
            b.Title.ToLower() == normalizedTitle);
        if (excludingBookId.HasValue)
            matches = matches.Where(b => b.Id != excludingBookId.Value);
        return await matches.AnyAsync(ct);
    }

    public async Task<HashSet<string>> ImportedSourceFilesAsync(CancellationToken ct = default) =>
        (await db.Books.AsNoTracking().Where(b => b.SourceFile != null)
            .Select(b => b.SourceFile!).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);

    public async Task AddAsync(Book book, CancellationToken ct = default)
    {
        db.Books.Add(book);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddRangeAsync(IReadOnlyCollection<Book> books, CancellationToken ct = default)
    {
        db.Books.AddRange(books);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Book book, CancellationToken ct = default)
    {
        // GetAsync loaded a tracked entity. No detached replacement or raw SQL required.
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Book book, CancellationToken ct = default)
    {
        db.Books.Remove(book);
        await db.SaveChangesAsync(ct);
    }
}
