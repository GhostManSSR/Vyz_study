namespace BookStore.Application.Services;

public static class BookReadingPreview
{
    public const int MaximumPages = 3;

    public static string[] FirstPages(IEnumerable<string> pages) =>
        pages.Take(MaximumPages).ToArray();
}
