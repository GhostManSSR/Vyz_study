using System.Windows;
using BookStore.Application.Services;

namespace BookStore.Desktop;

public partial class BookReaderWindow : Window
{
    private readonly string[] _pages;
    private int _pageIndex;

    public BookReaderWindow(string title, IReadOnlyList<string> pages)
    {
        InitializeComponent();
        _pages = BookReadingPreview.FirstPages(pages);
        if (_pages.Length == 0)
            throw new ArgumentException("Для чтения нужна хотя бы одна страница.", nameof(pages));

        Title = "Чтение — " + title;
        ReaderTitle.Text = title;
        ShowPage();
    }

    private void ShowPage()
    {
        PageContent.Text = _pages[_pageIndex];
        PageNumberText.Text = $"Страница {_pageIndex + 1} из {_pages.Length}";
        PreviousPageButton.IsEnabled = _pageIndex > 0;
        NextPageButton.IsEnabled = _pageIndex < _pages.Length - 1;
    }

    private void PreviousPageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pageIndex <= 0) return;
        _pageIndex--;
        ShowPage();
    }

    private void NextPageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pageIndex >= _pages.Length - 1) return;
        _pageIndex++;
        ShowPage();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
