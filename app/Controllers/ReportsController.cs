using LibraryApi.Data;
using LibraryApi.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(LibraryContext db) : ControllerBase
{
    [HttpGet("popular-books")]
    public async Task<List<PopularBookDto>> PopularBooks(int top = 10) =>
        await db.Loans
            .GroupBy(l => new { l.BookId, l.Book.Title })
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Title)
            .Take(top)
            .Select(g => new PopularBookDto(g.Key.BookId, g.Key.Title, g.Count()))
            .ToListAsync();

    [HttpGet("genres")]
    public async Task<List<GenreStatDto>> Genres() =>
        await db.Genres
            .OrderByDescending(g => g.Books.SelectMany(b => b.Loans).Count())
            .Select(g => new GenreStatDto(g.Name, g.Books.Count, g.Books.SelectMany(b => b.Loans).Count()))
            .ToListAsync();

    [HttpGet("librarians")]
    public async Task<List<LibrarianStatDto>> Librarians(int days = 90)
    {
        var since = DateOnly.FromDateTime(DateTime.Today).AddDays(-days);
        return await db.Librarians
            .OrderByDescending(l => l.Loans.Count(x => x.IssuedAt >= since))
            .Select(l => new LibrarianStatDto(
                l.LastName + " " + l.FirstName, l.Position,
                l.Loans.Count(x => x.IssuedAt >= since), l.IsActive))
            .ToListAsync();
    }

    [HttpGet("debtors")]
    public async Task<List<DebtorDto>> Debtors() =>
        await db.Readers
            .Where(r => LibraryContext.ReaderDebt(r.ReaderId) > 0)
            .OrderByDescending(r => LibraryContext.ReaderDebt(r.ReaderId))
            .Select(r => new DebtorDto(
                r.ReaderId, r.CardNumber, r.LastName + " " + r.FirstName,
                LibraryContext.ReaderActiveLoans(r.ReaderId),
                LibraryContext.ReaderDebt(r.ReaderId), r.IsBlocked))
            .ToListAsync();
}
