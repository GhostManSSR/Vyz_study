using BookStore.Domain.Entities;

namespace BookStore.Domain.Repositories;

public interface IBookRepository
{
    Task<IReadOnlyList<Book>> ListAsync(string? query, decimal? minPrice, decimal? maxPrice,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Book> Books, int TotalCount)> ListPageAsync(string? query,
        decimal? minPrice, decimal? maxPrice, int page, int pageSize,
        CancellationToken cancellationToken = default);
    Task<Book?> GetAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasTitleForAuthorAsync(string title, int authorId, int? excludingBookId = null,
        CancellationToken cancellationToken = default);
    Task<HashSet<string>> ImportedSourceFilesAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Book book, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IReadOnlyCollection<Book> books, CancellationToken cancellationToken = default);
    Task UpdateAsync(Book book, CancellationToken cancellationToken = default);
    Task DeleteAsync(Book book, CancellationToken cancellationToken = default);
}
