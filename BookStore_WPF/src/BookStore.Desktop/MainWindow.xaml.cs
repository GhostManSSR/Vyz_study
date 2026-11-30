using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BookStore.Application.Models;
using BookStore.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookStore.Desktop;

/// <summary>
/// Presentation only: collects inputs, invokes application services, renders DTOs.
/// No SQL statements, DbContext usage or domain persistence logic in this window.
/// Each operation gets its own DI scope (and therefore its own EF Core DbContext).
/// </summary>
public partial class MainWindow : Window
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _configuration;
    private readonly CancellationTokenSource _lifetime = new();
    private bool _initialized;
    private bool _busy;
    private bool _loadingLists;

    public MainWindow(IServiceScopeFactory scopes, IConfiguration configuration)
    {
        _scopes = scopes;
        _configuration = configuration;
        InitializeComponent();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_initialized) return;
        _initialized = true;

        // A failed startup import must not prevent the user from opening the interface.
        // This also produces a useful connection/migration error instead of a crash.
        if (_configuration.GetValue("Import:OnStartup", true))
        {
            await RunUiAsync(async () =>
            {
                using var scope = _scopes.CreateScope();
                ImportReport report = await scope.ServiceProvider
                    .GetRequiredService<BookImportService>().ImportAsync(_lifetime.Token);
                ShowImportReport(report);
            }, "Начальный импорт книг...");
        }
        await RunUiAsync(RefreshAllAsync, "Загрузка каталога...");
    }

    private void Window_Closing(object? sender, CancelEventArgs e) => _lifetime.Cancel();

    private async Task RunUiAsync(Func<Task> operation, string? pendingStatus = null)
    {
        if (_busy || _lifetime.IsCancellationRequested) return;
        _busy = true;
        MainTabs.IsEnabled = false;
        BusyBar.Visibility = Visibility.Visible;
        Mouse.OverrideCursor = Cursors.Wait;
        if (!string.IsNullOrWhiteSpace(pendingStatus)) StatusText.Text = pendingStatus;
        try
        {
            await operation();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            StatusText.Text = "Операция отменена.";
        }
        catch (Exception exception)
        {
            string details = exception.GetBaseException().Message;
            StatusText.Text = "Ошибка: " + details;
            MessageBox.Show(this, details + "\n\nПроверьте доступность PostgreSQL и миграции Liquibase.",
                "BookStore — ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Mouse.OverrideCursor = null;
            BusyBar.Visibility = Visibility.Collapsed;
            MainTabs.IsEnabled = true;
            _busy = false;
        }
    }

    private async Task RefreshAllAsync()
    {
        int? catalogId = (CatalogGrid.SelectedItem as BookSummary)?.Id;
        int? editorId = (AdminBooksGrid.SelectedItem as BookSummary)?.Id;
        using var scope = _scopes.CreateScope();
        var provider = scope.ServiceProvider;

        // All operations within one scope are awaited sequentially, never concurrently.
        var authors = await provider.GetRequiredService<AuthorService>().ListAsync(_lifetime.Token);
        var books = await provider.GetRequiredService<BookService>()
            .ListAsync(SearchTextBox.Text, _lifetime.Token);
        var adminBooks = await provider.GetRequiredService<BookService>()
            .ListAsync(ct: _lifetime.Token);
        var orders = await provider.GetRequiredService<OrderService>().ListRecentAsync(_lifetime.Token);

        _loadingLists = true;
        try
        {
            AdminAuthorsCombo.ItemsSource = authors;
            AdminAuthorsList.ItemsSource = authors;
            CatalogGrid.ItemsSource = books;
            AdminBooksGrid.ItemsSource = adminBooks;
            BookCountText.Text = $"{books.Count} книг";

            // Preserve selection after CRUD/refresh if the book still exists.
            CatalogGrid.SelectedItem = books.FirstOrDefault(b => b.Id == catalogId) ?? books.FirstOrDefault();
            AdminBooksGrid.SelectedItem = adminBooks.FirstOrDefault(b => b.Id == editorId);
            OrdersGrid.ItemsSource = orders;
        }
        finally
        {
            _loadingLists = false;
        }

        FillEditorFromSelection();
        await LoadBookDetailsAsync();
        StatusText.Text = $"Каталог обновлён: {books.Count} книг, {authors.Count} авторов, {orders.Count} заказов.";
    }

    private async Task LoadBookDetailsAsync()
    {
        var selected = CatalogGrid.SelectedItem as BookSummary;
        if (selected is null)
        {
            SelectedBookTitle.Text = "Выберите книгу";
            SelectedBookMeta.Text = "";
            SelectedBookDescription.Text = "";
            SelectedBookContent.Text = "";
            OrderButton.IsEnabled = false;
            return;
        }

        using var scope = _scopes.CreateScope();
        var details = await scope.ServiceProvider.GetRequiredService<BookService>()
            .GetAsync(selected.Id, _lifetime.Token);
        if (details is null)
        {
            SelectedBookTitle.Text = "Книга удалена";
            SelectedBookMeta.Text = "Обновите список";
            SelectedBookDescription.Text = "";
            SelectedBookContent.Text = "";
            OrderButton.IsEnabled = false;
            return;
        }

        SelectedBookTitle.Text = details.Title;
        SelectedBookMeta.Text = $"{details.Author}  •  {details.Price:N2} ₽";
        SelectedBookDescription.Text = string.IsNullOrWhiteSpace(details.Description)
            ? "Описание не добавлено." : details.Description;
        const int maxPreview = 8000;
        SelectedBookContent.Text = string.IsNullOrWhiteSpace(details.Content)
            ? "Текст книги не загружен."
            : details.Content.Length <= maxPreview
                ? details.Content
                : details.Content[..maxPreview] + "\n\n… Показаны первые 8000 символов.";
        OrderButton.IsEnabled = true;
    }

    private void FillEditorFromSelection()
    {
        if (AdminBooksGrid.SelectedItem is not BookSummary book)
        {
            ClearEditor();
            return;
        }
        // A summary has no AuthorId; the author list is matched by name.
        var authors = (IEnumerable<AuthorSummary>?)AdminAuthorsCombo.ItemsSource;
        var author = authors?.FirstOrDefault(a => a.Name == book.Author);
        AdminTitleTextBox.Text = book.Title;
        AdminPriceTextBox.Text = book.Price.ToString("0.00", CultureInfo.CurrentCulture);
        AdminDescriptionTextBox.Text = book.Description;
        AdminAuthorsCombo.SelectedValue = author?.Id;
    }

    private void ClearEditor()
    {
        AdminTitleTextBox.Clear();
        AdminPriceTextBox.Clear();
        AdminDescriptionTextBox.Clear();
        AdminAuthorsCombo.SelectedIndex = -1;
    }

    private (string Title, int AuthorId, decimal Price, string Description) ReadEditor()
    {
        if (AdminAuthorsCombo.SelectedValue is not int authorId)
            throw new ArgumentException("Выберите автора книги.");
        string input = AdminPriceTextBox.Text.Trim();
        string normalized = input.Replace(',', '.');
        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal price))
            throw new ArgumentException("Некорректная цена. Пример: 499,90 или 499.90.");
        return (AdminTitleTextBox.Text, authorId, price, AdminDescriptionTextBox.Text);
    }

    private void ShowImportReport(ImportReport report)
    {
        string message = $"Файлов: {report.Files} · добавлено: {report.Imported} · " +
                         $"пропущено: {report.Skipped} · ошибок: {report.Errors}";
        if (report.ErrorMessages.Count > 0)
            message += "\n" + string.Join("\n", report.ErrorMessages);
        ImportSummaryText.Text = message;
        StatusText.Text = "Импорт завершён. " + message.Split('\n')[0];
    }

    private async void CatalogGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingLists) return;
        await RunUiAsync(LoadBookDetailsAsync, "Чтение книги...");
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e) =>
        await RunUiAsync(RefreshAllAsync, "Поиск книг...");

    private async void ResetSearchButton_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Clear();
        await RunUiAsync(RefreshAllAsync, "Загрузка книг...");
    }

    private async void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await RunUiAsync(RefreshAllAsync, "Поиск книг...");
        }
    }

    private async void OrderButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            if (CatalogGrid.SelectedItem is not BookSummary selected)
                throw new InvalidOperationException("Выберите книгу для заказа.");
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<OrderService>()
                .CreateAsync(selected.Id, OrderCustomerTextBox.Text, _lifetime.Token);
            OrderCustomerTextBox.Clear();
            await RefreshAllAsync();
            MessageBox.Show(this, "Заказ оформлен и сохранён в PostgreSQL.",
                "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }, "Оформление заказа...");
    }

    private void AdminBooksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_loadingLists) FillEditorFromSelection();
    }

    private void NewBookButton_Click(object sender, RoutedEventArgs e)
    {
        AdminBooksGrid.SelectedItem = null;
        ClearEditor();
    }

    private async void AddBookButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            var editor = ReadEditor();
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<BookService>()
                .CreateAsync(editor.Title, editor.AuthorId, editor.Price, editor.Description, _lifetime.Token);
            AdminBooksGrid.SelectedItem = null;
            await RefreshAllAsync();
            StatusText.Text = "Новая книга добавлена.";
        }, "Сохранение новой книги...");
    }

    private async void UpdateBookButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            if (AdminBooksGrid.SelectedItem is not BookSummary selected)
                throw new InvalidOperationException("Выберите книгу для изменения в таблице.");
            var editor = ReadEditor();
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<BookService>()
                .UpdateAsync(selected.Id, editor.Title, editor.AuthorId, editor.Price,
                    editor.Description, _lifetime.Token);
            await RefreshAllAsync();
            StatusText.Text = "Изменения сохранены в PostgreSQL.";
        }, "Обновление книги...");
    }

    private async void DeleteBookButton_Click(object sender, RoutedEventArgs e)
    {
        if (AdminBooksGrid.SelectedItem is not BookSummary selected)
        {
            MessageBox.Show(this, "Выберите книгу в таблице для удаления.", "BookStore");
            return;
        }
        if (MessageBox.Show(this, $"Удалить книгу «{selected.Title}»?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        await RunUiAsync(async () =>
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<BookService>()
                .DeleteAsync(selected.Id, _lifetime.Token);
            AdminBooksGrid.SelectedItem = null;
            await RefreshAllAsync();
            StatusText.Text = "Книга удалена.";
        }, "Удаление книги...");
    }

    private async void AddAuthorButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<AuthorService>()
                .CreateAsync(NewAuthorTextBox.Text, _lifetime.Token);
            NewAuthorTextBox.Clear();
            await RefreshAllAsync();
            StatusText.Text = "Автор добавлен.";
        }, "Добавление автора...");
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            using var scope = _scopes.CreateScope();
            var report = await scope.ServiceProvider.GetRequiredService<BookImportService>()
                .ImportAsync(_lifetime.Token);
            ShowImportReport(report);
            await RefreshAllAsync();
            ShowImportReport(report);
        }, "Параллельное чтение и импорт TXT-файлов...");
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) =>
        await RunUiAsync(RefreshAllAsync, "Обновление данных...");
}
