using BookStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Infrastructure.Persistence;

public sealed class BookStoreDbContext(DbContextOptions<BookStoreDbContext> options) : DbContext(options)
{
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Author>(entity =>
        {
            entity.ToTable("authors");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            entity.HasIndex(a => a.Name).IsUnique().HasDatabaseName("ux_authors_name");
        });

        modelBuilder.Entity<Book>(entity =>
        {
            entity.ToTable("books");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Id).HasColumnName("id");
            entity.Property(b => b.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(b => b.AuthorId).HasColumnName("author_id");
            entity.Property(b => b.Price).HasColumnName("price").HasPrecision(10, 2);
            entity.Property(b => b.Description).HasColumnName("description").HasMaxLength(800).IsRequired();
            entity.Property(b => b.Annotation).HasColumnName("annotation").HasColumnType("text").IsRequired();
            entity.Property(b => b.Content).HasColumnName("content").HasColumnType("text").IsRequired();
            entity.Property(b => b.SourceFile).HasColumnName("source_file").HasMaxLength(260);
            entity.Property(b => b.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("timestamp with time zone");
            entity.Property(b => b.StockQuantity).HasColumnName("stock_quantity").IsRequired();
            entity.Property(b => b.ReservedQuantity).HasColumnName("reserved_quantity").IsRequired();
            entity.Ignore(b => b.AvailableQuantity);
            entity.HasOne(b => b.Author).WithMany(a => a.Books)
                .HasForeignKey(b => b.AuthorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(b => b.AuthorId).HasDatabaseName("ix_books_author_id");
            entity.HasIndex(b => b.SourceFile).IsUnique().HasDatabaseName("ux_books_source_file")
                .HasFilter("source_file IS NOT NULL");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Id).HasColumnName("id");
            entity.Property(o => o.BookId).HasColumnName("book_id");
            entity.Property(o => o.CustomerName).HasColumnName("customer_name").HasMaxLength(80).IsRequired();
            entity.Property(o => o.UnitPrice).HasColumnName("unit_price").HasPrecision(10, 2);
            entity.Property(o => o.Quantity).HasColumnName("quantity").IsRequired();
            entity.Property(o => o.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(o => o.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("timestamp with time zone");
            entity.HasOne(o => o.Book).WithMany(b => b.Orders)
                .HasForeignKey(o => o.BookId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(o => o.BookId).HasDatabaseName("ix_orders_book_id");
        });
    }
}
