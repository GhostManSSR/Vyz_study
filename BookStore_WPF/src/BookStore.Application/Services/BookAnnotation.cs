namespace BookStore.Application.Services;

internal static class BookAnnotation
{
    public static string FromFirstPage(string page)
    {
        string paragraph = page.Split(["\r\n\r\n", "\n\n"], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Trim()).FirstOrDefault(part => part.Length > 0) ?? string.Empty;
        const int annotationLimit = 500;
        return paragraph.Length <= annotationLimit ? paragraph : paragraph[..annotationLimit].TrimEnd() + "…";
    }

    public static string FromContent(string content) =>
        FromFirstPage(content.Split('\f', 2)[0]);
}
