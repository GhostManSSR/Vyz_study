using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BookStore.Application.Models;
using BookStore.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace BookStore.Desktop;

/// <summary>
/// Presentation only: collects inputs, invokes application services, renders DTOs.
/// No SQL statements, DbContext usage or domain persistence logic in this window.
/// Each operation gets its own DI scope (and therefore its own EF Core DbContext).
/// </summary>
public partial class MainWindow : Window
{
    private const int CatalogPageSize = 20;
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _configuration;
    private readonly CancellationTokenSource _lifetime = new();
    private bool _initialized;
    private bool _busy;
    private bool _loadingLists;
    private int _catalogPage = 1;
    private int _catalogTotalPages = 1;
    private string[] _selectedBookPages = [];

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
        var (minPrice, maxPrice) = ReadPriceFilters();
        var bookService = provider.GetRequiredService<BookService>();
        var catalog = await bookService.ListPageAsync(SearchTextBox.Text, minPrice, maxPrice,
            _catalogPage, CatalogPageSize, _lifetime.Token);
        if (_catalogPage > catalog.TotalPages)
        {
            _catalogPage = catalog.TotalPages;
            catalog = await bookService.ListPageAsync(SearchTextBox.Text, minPrice, maxPrice,
                _catalogPage, CatalogPageSize, _lifetime.Token);
        }
        _catalogTotalPages = catalog.TotalPages;
        var adminBooks = await provider.GetRequiredService<BookService>()
            .ListAsync(ct: _lifetime.Token);
        var orders = await provider.GetRequiredService<OrderService>().ListRecentAsync(_lifetime.Token);

        _loadingLists = true;
        try
        {
            AdminAuthorsCombo.ItemsSource = authors;
            AdminAuthorsList.ItemsSource = authors;
            CatalogGrid.ItemsSource = catalog.Books;
            AdminBooksGrid.ItemsSource = adminBooks;
            BookCountText.Text = $"{catalog.TotalCount} книг";
            PageStatusText.Text = $"Страница {_catalogPage} из {catalog.TotalPages}";
            PreviousPageButton.IsEnabled = _catalogPage > 1;
            NextPageButton.IsEnabled = _catalogPage < catalog.TotalPages;

            // Preserve selection after CRUD/refresh if the book still exists.
            CatalogGrid.SelectedItem = catalog.Books.FirstOrDefault(b => b.Id == catalogId)
                ?? catalog.Books.FirstOrDefault();
            AdminBooksGrid.SelectedItem = adminBooks.FirstOrDefault(b => b.Id == editorId);
            OrdersGrid.ItemsSource = orders;
        }
        finally
        {
            _loadingLists = false;
        }

        FillEditorFromSelection();
        await LoadBookDetailsAsync();
        StatusText.Text = $"Каталог: {catalog.TotalCount} книг, страница {_catalogPage} из {catalog.TotalPages}, " +
                          $"{authors.Count} авторов, {orders.Count} заказов.";
    }

    private async Task LoadBookDetailsAsync()
    {
        var selected = CatalogGrid.SelectedItem as BookSummary;
        if (selected is null)
        {
            SelectedBookTitle.Text = "Выберите книгу";
            SelectedBookMeta.Text = "";
            SelectedBookDescription.Text = "";
            _selectedBookPages = [];
            ReadBookButton.IsEnabled = false;
            ReadBookButton.Visibility = Visibility.Collapsed;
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
            _selectedBookPages = [];
            ReadBookButton.IsEnabled = false;
            ReadBookButton.Visibility = Visibility.Collapsed;
            OrderButton.IsEnabled = false;
            return;
        }

        SelectedBookTitle.Text = details.Title;
        var bookSummary = CatalogGrid.SelectedItem as BookSummary;
        int availableQuantity = bookSummary?.AvailableQuantity ?? 0;
        SelectedBookMeta.Text = $"{details.Author}  •  {details.Price:N2} ₽  •  В наличии: {availableQuantity}";
        SelectedBookDescription.Text = string.IsNullOrWhiteSpace(details.Annotation)
            ? "Аннотация не добавлена." : details.Annotation;
        _selectedBookPages = details.Content.Split('\f', StringSplitOptions.RemoveEmptyEntries);
        ReadBookButton.Visibility = Visibility.Visible;
        ReadBookButton.IsEnabled = _selectedBookPages.Length > 0;
        OrderButton.IsEnabled = availableQuantity > 0;
    }

    private (decimal? MinPrice, decimal? MaxPrice) ReadPriceFilters()
    {
        decimal? minPrice = ParseOptionalPrice(MinPriceTextBox.Text, "минимальной");
        decimal? maxPrice = ParseOptionalPrice(MaxPriceTextBox.Text, "максимальной");
        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            throw new ArgumentException("Минимальная цена не может быть больше максимальной.");
        return (minPrice, maxPrice);
    }

    private static decimal? ParseOptionalPrice(string text, string label)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        string normalized = text.Trim().Replace(',', '.');
        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal price) || price < 0)
            throw new ArgumentException($"Укажите корректную {label} цену (например, 499,90).");
        return price;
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
        AdminAnnotationTextBox.Text = book.Annotation;
        AdminStockTextBox.Text = book.StockQuantity.ToString(CultureInfo.InvariantCulture);
        AdminAuthorsCombo.SelectedValue = author?.Id;
    }

    private void ClearEditor()
    {
        AdminTitleTextBox.Clear();
        AdminPriceTextBox.Clear();
        AdminAnnotationTextBox.Clear();
        AdminStockTextBox.Text = "10";
        AdminAuthorsCombo.SelectedIndex = -1;
    }

    private (string Title, int AuthorId, decimal Price, string Annotation, int StockQuantity) ReadEditor()
    {
        if (AdminAuthorsCombo.SelectedValue is not int authorId)
            throw new ArgumentException("Выберите автора книги.");
        string input = AdminPriceTextBox.Text.Trim();
        string normalized = input.Replace(',', '.');
        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal price))
            throw new ArgumentException("Некорректная цена. Пример: 499,90 или 499.90.");
        if (!int.TryParse(AdminStockTextBox.Text.Trim(), NumberStyles.None,
                CultureInfo.InvariantCulture, out int stockQuantity) || stockQuantity < 0)
            throw new ArgumentException("Остаток должен быть целым неотрицательным числом.");
        return (AdminTitleTextBox.Text, authorId, price, AdminAnnotationTextBox.Text, stockQuantity);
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

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        _catalogPage = 1;
        await RunUiAsync(RefreshAllAsync, "Поиск книг...");
    }

    private async void ResetSearchButton_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Clear();
        MinPriceTextBox.Clear();
        MaxPriceTextBox.Clear();
        _catalogPage = 1;
        await RunUiAsync(RefreshAllAsync, "Загрузка книг...");
    }

    private async void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _catalogPage = 1;
            await RunUiAsync(RefreshAllAsync, "Поиск книг...");
        }
    }

    private async void PreviousPageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_catalogPage <= 1) return;
        _catalogPage--;
        await RunUiAsync(RefreshAllAsync, "Загрузка страницы каталога...");
    }

    private async void NextPageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_catalogPage >= _catalogTotalPages) return;
        _catalogPage++;
        await RunUiAsync(RefreshAllAsync, "Загрузка страницы каталога...");
    }

    private void ReadBookButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedBookPages.Length == 0 ||
            CatalogGrid.SelectedItem is not BookSummary selected)
            return;

        var reader = new BookReaderWindow(selected.Title, _selectedBookPages) { Owner = this };
        reader.ShowDialog();
    }

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Экспорт каталога",
            Filter = "JSON (*.json)|*.json|CSV (*.csv)|*.csv|TXT (*.txt)|*.txt",
            FilterIndex = 1,
            AddExtension = true,
            OverwritePrompt = true,
            FileName = "books"
        };
        if (dialog.ShowDialog(this) != true) return;

        string format = dialog.FilterIndex switch { 1 => "json", 2 => "csv", 3 => "txt", _ => "json" };
        await RunUiAsync(async () =>
        {
            var (minPrice, maxPrice) = ReadPriceFilters();
            using var scope = _scopes.CreateScope();
            string content = await scope.ServiceProvider.GetRequiredService<BookExportService>()
                .ExportAsync(format, SearchTextBox.Text, minPrice, maxPrice, _lifetime.Token);
            await File.WriteAllTextAsync(dialog.FileName, content, new UTF8Encoding(true), _lifetime.Token);
            StatusText.Text = $"Каталог экспортирован: {dialog.FileName}";
        }, "Экспорт каталога...");
    }

    private async void OrderButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            if (CatalogGrid.SelectedItem is not BookSummary selected)
                throw new InvalidOperationException("Выберите книгу для заказа.");
            using var scope = _scopes.CreateScope();
            if (!int.TryParse(OrderQuantityTextBox.Text.Trim(), NumberStyles.None,
                    CultureInfo.InvariantCulture, out int quantity) || quantity < 1)
                throw new ArgumentException("Укажите положительное целое количество книг.");
            await scope.ServiceProvider.GetRequiredService<OrderService>()
                .CreateAsync(selected.Id, OrderCustomerTextBox.Text, quantity, _lifetime.Token);
            OrderCustomerTextBox.Clear();
            OrderQuantityTextBox.Text = "1";
            await RefreshAllAsync();
            MessageBox.Show(this, "Заказ оформлен, книги зарезервированы.",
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
                .CreateAsync(editor.Title, editor.AuthorId, editor.Price, editor.Annotation,
                    editor.StockQuantity, _lifetime.Token);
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
                    editor.Annotation, editor.StockQuantity, _lifetime.Token);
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

    private void OrdersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        bool canManage = (OrdersGrid.SelectedItem as OrderSummary)?.IsReserved == true;
        FulfillOrderButton.IsEnabled = canManage;
        CancelReservationButton.IsEnabled = canManage;
    }

    private async void FulfillOrderButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            if (OrdersGrid.SelectedItem is not OrderSummary { IsReserved: true } selected)
                throw new InvalidOperationException("Выберите активный резерв.");
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<OrderService>()
                .FulfillAsync(selected.Id, _lifetime.Token);
            await RefreshAllAsync();
            StatusText.Text = "Резерв выполнен, остаток уменьшен.";
        }, "Выполнение резерва...");
    }

    private async void CancelReservationButton_Click(object sender, RoutedEventArgs e)
    {
        await RunUiAsync(async () =>
        {
            if (OrdersGrid.SelectedItem is not OrderSummary { IsReserved: true } selected)
                throw new InvalidOperationException("Выберите активный резерв.");
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<OrderService>()
                .CancelAsync(selected.Id, _lifetime.Token);
            await RefreshAllAsync();
            StatusText.Text = "Резерв отменён, книги возвращены в доступный остаток.";
        }, "Отмена резерва...");
    }
}
