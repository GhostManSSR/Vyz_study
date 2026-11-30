using BookStore.Domain.Entities;

namespace BookStore.Domain.Repositories;

public interface IBookRepository
{
    Task<IReadOnlyList<Book>> ListAsync(string? query, CancellationToken cancellationToken = default);
    Task<Book?> GetAsync(int id, CancellationToken cancellationToken = default);
    Task<HashSet<string>> ImportedSourceFilesAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Book book, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IReadOnlyCollection<Book> books, CancellationToken cancellationToken = default);
    Task UpdateAsync(Book book, CancellationToken cancellationToken = default);
    Task DeleteAsync(Book book, CancellationToken cancellationToken = default);
}
