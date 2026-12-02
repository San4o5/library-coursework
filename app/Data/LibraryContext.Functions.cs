using LibraryApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace LibraryApi.Data;

public partial class LibraryContext
{
    [DbFunction("reader_debt", "public")]
    public static decimal ReaderDebt(int readerId) => throw new NotSupportedException();

    [DbFunction("reader_active_loans", "public")]
    public static int ReaderActiveLoans(int readerId) => throw new NotSupportedException();

    public virtual DbSet<BookSearchResult> BookSearchResults { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Librarian>().Property(e => e.IsActive).ValueGeneratedNever();
        modelBuilder.Entity<Book>().Property(e => e.TotalCopies).ValueGeneratedNever();

        var availableCopies = modelBuilder.Entity<Book>().Property(e => e.AvailableCopies).ValueGeneratedOnAddOrUpdate();
        availableCopies.Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
        availableCopies.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        modelBuilder.Entity<BookSearchResult>(entity =>
        {
            entity.HasNoKey().ToView(null);
            entity.Property(e => e.BookId).HasColumnName("book_id");
            entity.Property(e => e.Title).HasColumnName("title");
            entity.Property(e => e.Authors).HasColumnName("authors");
            entity.Property(e => e.Genre).HasColumnName("genre");
            entity.Property(e => e.PublishYear).HasColumnName("publish_year");
            entity.Property(e => e.AvailableCopies).HasColumnName("available_copies");
            entity.Property(e => e.TotalCopies).HasColumnName("total_copies");
        });
    }
}
