using System.Globalization;
using BookStore.Application.Models;

namespace BookStore.Application.Services;

public sealed class BookTextParser
{
    public ParsedBook Parse(string text, string sourceFile)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("Файл пуст.");

        using var reader = new StringReader(text.TrimStart('\uFEFF'));
        string? title = null, author = null, priceText = null, annotation = null;
        bool separatorFound = false;

        for (int i = 0; i < 20; i++)
        {
            var line = reader.ReadLine();
            if (line is null) break;
            if (line.Trim() == "---")
            {
                separatorFound = true;
                break;
            }
            int colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();
            switch (key)
            {
                case "title": title = value; break;
                case "author": author = value; break;
                case "price": priceText = value; break;
                case "annotation": annotation = value; break;
            }
        }

        if (!separatorFound || string.IsNullOrWhiteSpace(title) ||
            string.IsNullOrWhiteSpace(author) || string.IsNullOrWhiteSpace(priceText))
            throw new FormatException("Нужны заголовки Title, Author, Price и разделитель ---.");
        if (!decimal.TryParse(priceText, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal price))
            throw new FormatException("Цена должна быть числом с точкой, например 499.90.");
        var content = reader.ReadToEnd().Trim();
        if (content.Length == 0) throw new FormatException("Текст книги пуст.");
        if (content.Length > 1_000_000) throw new FormatException("Текст книги слишком большой.");
        string[] pages = content.Replace("\f", "\n=== PAGE ===\n", StringComparison.Ordinal)
            .Split("=== PAGE ===", StringSplitOptions.None)
            .Select(page => page.Trim())
            .Where(page => page.Length > 0)
            .ToArray();
        if (pages.Length == 0) throw new FormatException("Текст книги не содержит страниц.");
        annotation = string.IsNullOrWhiteSpace(annotation)
            ? BookAnnotation.FromFirstPage(pages[0])
            : annotation.Trim();
        if (annotation.Length > 5000)
            throw new FormatException("Аннотация не должна превышать 5000 символов.");

        return new ParsedBook(sourceFile, title.Trim(), author.Trim(), price, annotation, pages);
    }
}
