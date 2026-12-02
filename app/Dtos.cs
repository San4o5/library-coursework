using System.ComponentModel.DataAnnotations;

namespace LibraryApi.Dtos;

public record GenreDto(int GenreId, string Name, string? Description, int BooksCount);

public record GenreInput(
    [Required, MaxLength(50)] string Name,
    string? Description);

public record AuthorDto(
    int AuthorId,
    string LastName,
    string FirstName,
    string? MiddleName,
    short? BirthYear,
    string? Country,
    int BooksCount);

public record AuthorInput(
    [Required, MaxLength(50)] string LastName,
    [Required, MaxLength(50)] string FirstName,
    [MaxLength(50)] string? MiddleName,
    [Range(1, 2100)] short? BirthYear,
    [MaxLength(60)] string? Country);

public record BookAuthorDto(int AuthorId, string FullName);

public record BookDto(
    int BookId,
    string Title,
    string? Isbn,
    int GenreId,
    string Genre,
    string? Publisher,
    short? PublishYear,
    short? Pages,
    int TotalCopies,
    int AvailableCopies,
    List<BookAuthorDto> Authors);

public record BookInput(
    [Required, MaxLength(200)] string Title,
    [MaxLength(17)] string? Isbn,
    [Range(1, int.MaxValue)] int GenreId,
    [MaxLength(100)] string? Publisher,
    [Range(1450, 2100)] short? PublishYear,
    [Range(1, short.MaxValue)] short? Pages,
    [Range(1, 1000)] int TotalCopies,
    [MinLength(1)] List<int> AuthorIds);

public record ReaderDto(
    int ReaderId,
    string CardNumber,
    string LastName,
    string FirstName,
    string? MiddleName,
    DateOnly? BirthDate,
    string? Phone,
    string? Email,
    string? Address,
    DateOnly RegisteredAt,
    bool IsBlocked,
    int ActiveLoans,
    decimal Debt);

public record ReaderInput(
    [Required, MaxLength(50)] string LastName,
    [Required, MaxLength(50)] string FirstName,
    [MaxLength(50)] string? MiddleName,
    DateOnly? BirthDate,
    [MaxLength(20)] string? Phone,
    [EmailAddress, MaxLength(100)] string? Email,
    [MaxLength(200)] string? Address,
    bool IsBlocked = false);

public record LibrarianDto(
    int LibrarianId,
    string LastName,
    string FirstName,
    string? MiddleName,
    string Position,
    string Login,
    DateOnly HiredAt,
    bool IsActive);

public record LibrarianInput(
    [Required, MaxLength(50)] string LastName,
    [Required, MaxLength(50)] string FirstName,
    [MaxLength(50)] string? MiddleName,
    [Required, AllowedValues("бібліотекар", "старший бібліотекар", "завідувач")] string Position,
    [Required, MaxLength(30)] string Login,
    bool IsActive = true);

public enum LoanStatus { All, Active, Overdue, Returned }

public record LoanDto(
    int LoanId,
    int BookId,
    string BookTitle,
    int ReaderId,
    string CardNumber,
    string ReaderName,
    string LibrarianName,
    DateOnly IssuedAt,
    DateOnly DueDate,
    DateOnly? ReturnedAt,
    decimal FineAmount,
    bool FinePaid);

public record IssueRequest(
    [Range(1, int.MaxValue)] int ReaderId,
    [Range(1, int.MaxValue)] int BookId,
    [Range(1, int.MaxValue)] int LibrarianId,
    [Range(1, 60)] int Days = 14);

public record ReturnResult(int LoanId, decimal Fine);

public record PopularBookDto(int BookId, string Title, int LoansCount);

public record GenreStatDto(string Genre, int BooksCount, int LoansCount);

public record LibrarianStatDto(string Librarian, string Position, int Issued, bool IsActive);

public record DebtorDto(int ReaderId, string CardNumber, string ReaderName, int ActiveLoans, decimal Debt, bool IsBlocked);
