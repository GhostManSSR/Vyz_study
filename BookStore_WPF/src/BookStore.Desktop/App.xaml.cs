using System.IO;
using System.Windows;
using BookStore.Application.Services;
using BookStore.Domain.Repositories;
using BookStore.Infrastructure.Persistence;
using BookStore.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BookStore.Desktop;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var builder = Host.CreateApplicationBuilder(e.Args);
            builder.Configuration.AddJsonFile(
                Path.Combine(AppContext.BaseDirectory, "appsettings.json"),
                optional: false, reloadOnChange: false);
            builder.Configuration.AddEnvironmentVariables();

            var connectionString = builder.Configuration.GetConnectionString("BookStore");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Укажите ConnectionStrings__BookStore.");

            builder.Services.AddDbContext<BookStoreDbContext>(options => options.UseNpgsql(connectionString));
            builder.Services.AddScoped<IBookRepository, EfBookRepository>();
            builder.Services.AddScoped<IAuthorRepository, EfAuthorRepository>();
            builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
            builder.Services.AddScoped<AuthorService>();
            builder.Services.AddScoped<BookService>();
            builder.Services.AddScoped<BookExportService>();
            builder.Services.AddScoped<OrderService>();
            builder.Services.AddSingleton<BookTextParser>();
            builder.Services.AddSingleton<ImportGate>();

            string configuredDirectory = builder.Configuration["Import:Directory"] ?? "books";
            string importDirectory = Path.IsPathRooted(configuredDirectory)
                ? configuredDirectory
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredDirectory));
            int maxParallelism = builder.Configuration.GetValue<int?>("Import:MaxParallelism") ?? 4;
            builder.Services.AddScoped(sp => new BookImportService(
                sp.GetRequiredService<IBookRepository>(),
                sp.GetRequiredService<IAuthorRepository>(),
                sp.GetRequiredService<BookTextParser>(),
                sp.GetRequiredService<ImportGate>(),
                importDirectory,
                maxParallelism));
            builder.Services.AddSingleton<MainWindow>();

            _host = builder.Build();
            MainWindow = _host.Services.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }
        catch (Exception error)
        {
            MessageBox.Show("Не удалось запустить BookStore:\n" + error.Message,
                "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }
}
