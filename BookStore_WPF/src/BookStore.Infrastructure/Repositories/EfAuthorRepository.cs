using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;
using BookStore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Infrastructure.Repositories;

public sealed class EfAuthorRepository(BookStoreDbContext db) : IAuthorRepository
{
    public async Task<IReadOnlyList<Author>> ListAsync(CancellationToken ct = default) =>
        await db.Authors.AsNoTracking().OrderBy(a => a.Name).ToListAsync(ct);

    public Task<Author?> GetAsync(int id, CancellationToken ct = default) =>
        db.Authors.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task AddAsync(Author author, CancellationToken ct = default)
    {
        db.Authors.Add(author);
        await db.SaveChangesAsync(ct);
    }
}
