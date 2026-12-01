using System.Collections.Concurrent;
using System.Text;
using BookStore.Application.Models;
using BookStore.Domain.Entities;
using BookStore.Domain.Repositories;

namespace BookStore.Application.Services;

public sealed class BookImportService(
    IBookRepository books, IAuthorRepository authors, BookTextParser parser,
    ImportGate gate, string importDirectory, int maxParallelism)
{
    private const long MaxFileBytes = 512 * 1024;

    public async Task<ImportReport> ImportAsync(CancellationToken ct = default)
    {
        await gate.Semaphore.WaitAsync(ct);
        try
        {
            if (!Directory.Exists(importDirectory))
                throw new DirectoryNotFoundException($"Папка импорта не существует: {importDirectory}");

            string[] paths = Directory.GetFiles(importDirectory, "*.txt", SearchOption.TopDirectoryOnly);
            Array.Sort(paths, StringComparer.Ordinal);
            var parsed = new ConcurrentBag<ParsedBook>();
            var errors = new ConcurrentBag<string>();
            var parallelOptions = new ParallelOptions
            {
                CancellationToken = ct,
                MaxDegreeOfParallelism = Math.Clamp(maxParallelism, 1, 16)
            };

            await Parallel.ForEachAsync(paths, parallelOptions, async (path, cancellationToken) =>
            {
                var source = Path.GetFileName(path);
                try
                {
                    var info = new FileInfo(path);
                    if (info.Length > MaxFileBytes)
                        throw new FormatException("Файл превышает лимит 512 КБ.");
                    var content = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken);
                    parsed.Add(parser.Parse(content, source));
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                               or FormatException or ArgumentException)
                {
                    errors.Add($"{source}: {ex.Message}");
                }
            });

            var knownSources = await books.ImportedSourceFilesAsync(ct);
            var authorCache = (await authors.ListAsync(ct))
                .ToDictionary(a => a.Name, a => a.Id, StringComparer.OrdinalIgnoreCase);
            var newBooks = new List<Book>();
            var seenTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int skipped = 0;

            foreach (var item in parsed.OrderBy(p => p.SourceFile, StringComparer.Ordinal))
            {
                if (knownSources.Contains(item.SourceFile))
                {
                    skipped++;
                    continue;
                }
                try
                {
                    if (!authorCache.TryGetValue(item.Author, out int authorId))
                    {
                        var author = new Author(item.Author);
                        await authors.AddAsync(author, ct);
                        authorId = author.Id;
                        authorCache.Add(author.Name, authorId);
                    }
                    string titleKey = $"{authorId}:{item.Title.Trim()}";
                    if (!seenTitles.Add(titleKey) ||
                        await books.HasTitleForAuthorAsync(item.Title, authorId, cancellationToken: ct))
                    {
                        skipped++;
                        continue;
                    }
                    var book = new Book(item.Title, authorId, item.Price,
                        "Импортирована из файла " + item.SourceFile,
                        string.Join("\f", item.Pages), item.SourceFile, item.Annotation);
                    newBooks.Add(book);
                    knownSources.Add(item.SourceFile);
                }
                catch (ArgumentException ex)
                {
                    errors.Add($"{item.SourceFile}: {ex.Message}");
                }
            }

            if (newBooks.Count > 0)
                await books.AddRangeAsync(newBooks, ct);

            return new ImportReport(paths.Length, newBooks.Count, skipped,
                errors.Count, errors.OrderBy(e => e, StringComparer.Ordinal).Take(12).ToArray());
        }
        finally
        {
            gate.Semaphore.Release();
        }
    }
}
