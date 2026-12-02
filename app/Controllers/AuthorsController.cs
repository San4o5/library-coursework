using System.Linq.Expressions;
using LibraryApi.Data;
using LibraryApi.Dtos;
using LibraryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/authors")]
public class AuthorsController(LibraryContext db) : ControllerBase
{
    private static readonly Expression<Func<Author, AuthorDto>> ToDto =
        a => new AuthorDto(a.AuthorId, a.LastName, a.FirstName, a.MiddleName, a.BirthYear, a.Country, a.Books.Count);

    [HttpGet]
    public async Task<List<AuthorDto>> GetAll(string? search)
    {
        var query = db.Authors.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => EF.Functions.ILike(a.LastName, $"%{search}%")
                                  || EF.Functions.ILike(a.FirstName, $"%{search}%"));

        return await query.OrderBy(a => a.LastName).ThenBy(a => a.FirstName).Select(ToDto).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AuthorDto>> Get(int id)
    {
        var author = await db.Authors.Where(a => a.AuthorId == id).Select(ToDto).FirstOrDefaultAsync();
        return author is null ? NotFound() : author;
    }

    [HttpPost]
    public async Task<ActionResult<AuthorDto>> Create(AuthorInput input)
    {
        var author = new Author();
        Apply(author, input);
        db.Authors.Add(author);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = author.AuthorId },
            await db.Authors.Where(a => a.AuthorId == author.AuthorId).Select(ToDto).FirstAsync());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, AuthorInput input)
    {
        var author = await db.Authors.FindAsync(id);
        if (author is null)
            return NotFound();

        Apply(author, input);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Authors.Where(a => a.AuthorId == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : NoContent();
    }

    private static void Apply(Author author, AuthorInput input)
    {
        author.LastName = input.LastName;
        author.FirstName = input.FirstName;
        author.MiddleName = input.MiddleName;
        author.BirthYear = input.BirthYear;
        author.Country = input.Country;
    }
}
