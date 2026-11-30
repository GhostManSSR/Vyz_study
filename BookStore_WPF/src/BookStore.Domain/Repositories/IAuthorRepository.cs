using BookStore.Domain.Entities;

namespace BookStore.Domain.Repositories;

public interface IAuthorRepository
{
    Task<IReadOnlyList<Author>> ListAsync(CancellationToken cancellationToken = default);
    Task<Author?> GetAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(Author author, CancellationToken cancellationToken = default);
}
