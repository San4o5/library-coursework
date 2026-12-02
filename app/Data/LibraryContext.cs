using System;
using System.Collections.Generic;
using LibraryApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Data;

public partial class LibraryContext : DbContext
{
    public LibraryContext(DbContextOptions<LibraryContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Author> Authors { get; set; }

    public virtual DbSet<Book> Books { get; set; }

    public virtual DbSet<Genre> Genres { get; set; }

    public virtual DbSet<Librarian> Librarians { get; set; }

    public virtual DbSet<Loan> Loans { get; set; }

    public virtual DbSet<Reader> Readers { get; set; }

    public virtual DbSet<VActiveLoan> VActiveLoans { get; set; }

    public virtual DbSet<VCatalog> VCatalogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.Entity<Author>(entity =>
        {
            entity.HasKey(e => e.AuthorId).HasName("aut_pk");

            entity.ToTable("authors");

            entity.HasIndex(e => new { e.LastName, e.FirstName }, "idx_authors_name");

            entity.Property(e => e.AuthorId).HasColumnName("author_id");
            entity.Property(e => e.BirthYear).HasColumnName("birth_year");
            entity.Property(e => e.Country)
                .HasMaxLength(60)
                .HasColumnName("country");
            entity.Property(e => e.FirstName)
                .HasMaxLength(50)
                .HasColumnName("first_name");
            entity.Property(e => e.LastName)
                .HasMaxLength(50)
                .HasColumnName("last_name");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(50)
                .HasColumnName("middle_name");
        });

        modelBuilder.Entity<Book>(entity =>
        {
            entity.HasKey(e => e.BookId).HasName("bok_pk");

            entity.ToTable("books");

            entity.HasIndex(e => e.Isbn, "bok_isbn_unq").IsUnique();

            entity.HasIndex(e => e.GenreId, "idx_books_genre");

            entity.HasIndex(e => e.Title, "idx_books_title_trgm")
                .HasMethod("gin")
                .HasOperators(new[] { "gin_trgm_ops" });

            entity.Property(e => e.BookId).HasColumnName("book_id");
            entity.Property(e => e.AvailableCopies)
                .HasDefaultValue(1)
                .HasColumnName("available_copies");
            entity.Property(e => e.GenreId).HasColumnName("genre_id");
            entity.Property(e => e.Isbn)
                .HasMaxLength(17)
                .HasColumnName("isbn");
            entity.Property(e => e.Pages).HasColumnName("pages");
            entity.Property(e => e.PublishYear).HasColumnName("publish_year");
            entity.Property(e => e.Publisher)
                .HasMaxLength(100)
                .HasColumnName("publisher");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .HasColumnName("title");
            entity.Property(e => e.TotalCopies)
                .HasDefaultValue(1)
                .HasColumnName("total_copies");

            entity.HasOne(d => d.Genre).WithMany(p => p.Books)
                .HasForeignKey(d => d.GenreId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("bok_gen_fk");

            entity.HasMany(d => d.Authors).WithMany(p => p.Books)
                .UsingEntity<Dictionary<string, object>>(
                    "BookAuthor",
                    r => r.HasOne<Author>().WithMany()
                        .HasForeignKey("AuthorId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("bka_aut_fk"),
                    l => l.HasOne<Book>().WithMany()
                        .HasForeignKey("BookId")
                        .HasConstraintName("bka_bok_fk"),
                    j =>
                    {
                        j.HasKey("BookId", "AuthorId").HasName("bka_pk");
                        j.ToTable("book_authors");
                        j.HasIndex(new[] { "AuthorId" }, "idx_book_authors_author");
                        j.IndexerProperty<int>("BookId").HasColumnName("book_id");
                        j.IndexerProperty<int>("AuthorId").HasColumnName("author_id");
                    });
        });

        modelBuilder.Entity<Genre>(entity =>
        {
            entity.HasKey(e => e.GenreId).HasName("gen_pk");

            entity.ToTable("genres");

            entity.HasIndex(e => e.Name, "gen_name_unq").IsUnique();

            entity.Property(e => e.GenreId).HasColumnName("genre_id");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Librarian>(entity =>
        {
            entity.HasKey(e => e.LibrarianId).HasName("lib_pk");

            entity.ToTable("librarians");

            entity.HasIndex(e => e.Login, "lib_login_unq").IsUnique();

            entity.Property(e => e.LibrarianId).HasColumnName("librarian_id");
            entity.Property(e => e.FirstName)
                .HasMaxLength(50)
                .HasColumnName("first_name");
            entity.Property(e => e.HiredAt)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("hired_at");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.LastName)
                .HasMaxLength(50)
                .HasColumnName("last_name");
            entity.Property(e => e.Login)
                .HasMaxLength(30)
                .HasColumnName("login");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(50)
                .HasColumnName("middle_name");
            entity.Property(e => e.Position)
                .HasMaxLength(50)
                .HasDefaultValueSql("'бібліотекар'::character varying")
                .HasColumnName("position");
        });

        modelBuilder.Entity<Loan>(entity =>
        {
            entity.HasKey(e => e.LoanId).HasName("lon_pk");

            entity.ToTable("loans");

            entity.HasIndex(e => e.BookId, "idx_loans_book");

            entity.HasIndex(e => e.LibrarianId, "idx_loans_librarian");

            entity.HasIndex(e => e.DueDate, "idx_loans_overdue").HasFilter("(returned_at IS NULL)");

            entity.HasIndex(e => e.ReaderId, "idx_loans_reader");

            entity.HasIndex(e => new { e.BookId, e.ReaderId }, "lon_active_unq")
                .IsUnique()
                .HasFilter("(returned_at IS NULL)");

            entity.Property(e => e.LoanId).HasColumnName("loan_id");
            entity.Property(e => e.BookId).HasColumnName("book_id");
            entity.Property(e => e.DueDate).HasColumnName("due_date");
            entity.Property(e => e.FineAmount)
                .HasPrecision(8, 2)
                .HasColumnName("fine_amount");
            entity.Property(e => e.FinePaid).HasColumnName("fine_paid");
            entity.Property(e => e.IssuedAt)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("issued_at");
            entity.Property(e => e.LibrarianId).HasColumnName("librarian_id");
            entity.Property(e => e.ReaderId).HasColumnName("reader_id");
            entity.Property(e => e.ReturnedAt).HasColumnName("returned_at");

            entity.HasOne(d => d.Book).WithMany(p => p.Loans)
                .HasForeignKey(d => d.BookId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("lon_bok_fk");

            entity.HasOne(d => d.Librarian).WithMany(p => p.Loans)
                .HasForeignKey(d => d.LibrarianId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("lon_lib_fk");

            entity.HasOne(d => d.Reader).WithMany(p => p.Loans)
                .HasForeignKey(d => d.ReaderId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("lon_rdr_fk");
        });

        modelBuilder.Entity<Reader>(entity =>
        {
            entity.HasKey(e => e.ReaderId).HasName("rdr_pk");

            entity.ToTable("readers");

            entity.HasIndex(e => new { e.LastName, e.FirstName }, "idx_readers_name");

            entity.HasIndex(e => e.CardNumber, "rdr_card_unq").IsUnique();

            entity.HasIndex(e => e.Email, "rdr_email_unq").IsUnique();

            entity.Property(e => e.ReaderId).HasColumnName("reader_id");
            entity.Property(e => e.Address)
                .HasMaxLength(200)
                .HasColumnName("address");
            entity.Property(e => e.BirthDate).HasColumnName("birth_date");
            entity.Property(e => e.CardNumber)
                .HasMaxLength(10)
                .HasDefaultValueSql("('R-'::text || lpad((nextval('reader_card_seq'::regclass))::text, 6, '0'::text))")
                .HasColumnName("card_number");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .HasColumnName("email");
            entity.Property(e => e.FirstName)
                .HasMaxLength(50)
                .HasColumnName("first_name");
            entity.Property(e => e.IsBlocked).HasColumnName("is_blocked");
            entity.Property(e => e.LastName)
                .HasMaxLength(50)
                .HasColumnName("last_name");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(50)
                .HasColumnName("middle_name");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .HasColumnName("phone");
            entity.Property(e => e.RegisteredAt)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("registered_at");
        });

        modelBuilder.Entity<VActiveLoan>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("v_active_loans");

            entity.Property(e => e.BookTitle)
                .HasMaxLength(200)
                .HasColumnName("book_title");
            entity.Property(e => e.CardNumber)
                .HasMaxLength(10)
                .HasColumnName("card_number");
            entity.Property(e => e.CurrentFine).HasColumnName("current_fine");
            entity.Property(e => e.DaysOverdue).HasColumnName("days_overdue");
            entity.Property(e => e.DueDate).HasColumnName("due_date");
            entity.Property(e => e.IssuedAt).HasColumnName("issued_at");
            entity.Property(e => e.LibrarianName).HasColumnName("librarian_name");
            entity.Property(e => e.LoanId).HasColumnName("loan_id");
            entity.Property(e => e.ReaderName).HasColumnName("reader_name");
        });

        modelBuilder.Entity<VCatalog>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("v_catalog");

            entity.Property(e => e.Authors).HasColumnName("authors");
            entity.Property(e => e.AvailableCopies).HasColumnName("available_copies");
            entity.Property(e => e.BookId).HasColumnName("book_id");
            entity.Property(e => e.Genre)
                .HasMaxLength(50)
                .HasColumnName("genre");
            entity.Property(e => e.IsAvailable).HasColumnName("is_available");
            entity.Property(e => e.PublishYear).HasColumnName("publish_year");
            entity.Property(e => e.Publisher)
                .HasMaxLength(100)
                .HasColumnName("publisher");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .HasColumnName("title");
            entity.Property(e => e.TotalCopies).HasColumnName("total_copies");
        });
        modelBuilder.HasSequence("reader_card_seq");

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
