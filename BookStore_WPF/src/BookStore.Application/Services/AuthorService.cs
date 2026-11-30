using BookStore.Application.Models;
using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;

namespace BookStore.Application.Services;

public sealed class AuthorService(IAuthorRepository authors)
{
    public async Task<IReadOnlyList<AuthorSummary>> ListAsync(CancellationToken ct = default) =>
        (await authors.ListAsync(ct)).Select(a => new AuthorSummary(a.Id, a.Name)).ToList();

    public async Task CreateAsync(string name, CancellationToken ct = default)
    {
        var author = new Author(name);
        var existing = await authors.ListAsync(ct);
        if (existing.Any(a => string.Equals(a.Name, author.Name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Автор с таким именем уже существует.");
        await authors.AddAsync(author, ct);
    }
}
