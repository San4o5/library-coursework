using System.Linq.Expressions;
using LibraryApi.Data;
using LibraryApi.Dtos;
using LibraryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/books")]
public class BooksController(LibraryContext db) : ControllerBase
{
    private static readonly Expression<Func<Book, BookDto>> ToDto =
        b => new BookDto(
            b.BookId, b.Title, b.Isbn, b.GenreId, b.Genre.Name, b.Publisher,
            b.PublishYear, b.Pages, b.TotalCopies, b.AvailableCopies,
            b.Authors.OrderBy(a => a.LastName)
                     .Select(a => new BookAuthorDto(a.AuthorId, a.LastName + " " + a.FirstName))
                     .ToList());

    [HttpGet]
    public async Task<List<VCatalog>> GetCatalog(string? search, string? genre, bool availableOnly = false)
    {
        var query = db.VCatalogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => EF.Functions.ILike(c.Title!, $"%{search}%")
                                  || EF.Functions.ILike(c.Authors!, $"%{search}%")
                                  || EF.Functions.ILike(c.Genre!, $"%{search}%"));
        if (!string.IsNullOrWhiteSpace(genre))
            query = query.Where(c => c.Genre == genre);
        if (availableOnly)
            query = query.Where(c => c.IsAvailable == true);

        return await query.OrderBy(c => c.Title).ToListAsync();
    }

    [HttpGet("search")]
    public async Task<List<BookSearchResult>> Search(string q) =>
        await db.BookSearchResults.FromSql($"SELECT * FROM search_books({q})").ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDto>> Get(int id)
    {
        var book = await db.Books.Where(b => b.BookId == id).Select(ToDto).FirstOrDefaultAsync();
        return book is null ? NotFound() : book;
    }

    [HttpGet("{id:int}/loans")]
    public async Task<List<LoanDto>> GetLoans(int id) =>
        await db.Loans.Where(l => l.BookId == id)
            .OrderByDescending(l => l.IssuedAt)
            .Select(LoansController.ToDto)
            .ToListAsync();

    [HttpPost]
    public async Task<ActionResult<BookDto>> Create(BookInput input)
    {
        var authors = await LoadAuthors(input.AuthorIds);
        if (authors is null)
            return Problem(statusCode: 400, title: "Не всіх авторів знайдено");

        var book = new Book { Authors = authors };
        Apply(book, input);
        db.Books.Add(book);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = book.BookId },
            await db.Books.Where(b => b.BookId == book.BookId).Select(ToDto).FirstAsync());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, BookInput input)
    {
        var book = await db.Books.Include(b => b.Authors).FirstOrDefaultAsync(b => b.BookId == id);
        if (book is null)
            return NotFound();

        var authors = await LoadAuthors(input.AuthorIds);
        if (authors is null)
            return Problem(statusCode: 400, title: "Не всіх авторів знайдено");

        Apply(book, input);
        foreach (var author in book.Authors.Where(a => !input.AuthorIds.Contains(a.AuthorId)).ToList())
            book.Authors.Remove(author);
        foreach (var author in authors.Where(a => book.Authors.All(x => x.AuthorId != a.AuthorId)))
            book.Authors.Add(author);

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Books.Where(b => b.BookId == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : NoContent();
    }

    private async Task<List<Author>?> LoadAuthors(List<int> ids)
    {
        var authors = await db.Authors.Where(a => ids.Contains(a.AuthorId)).ToListAsync();
        return authors.Count == ids.Distinct().Count() ? authors : null;
    }

    private static void Apply(Book book, BookInput input)
    {
        book.Title = input.Title;
        book.Isbn = input.Isbn;
        book.GenreId = input.GenreId;
        book.Publisher = input.Publisher;
        book.PublishYear = input.PublishYear;
        book.Pages = input.Pages;
        book.TotalCopies = input.TotalCopies;
    }
}
