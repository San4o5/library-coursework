using System.Linq.Expressions;
using LibraryApi.Data;
using LibraryApi.Dtos;
using LibraryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/librarians")]
public class LibrariansController(LibraryContext db) : ControllerBase
{
    private static readonly Expression<Func<Librarian, LibrarianDto>> ToDto =
        l => new LibrarianDto(l.LibrarianId, l.LastName, l.FirstName, l.MiddleName,
                              l.Position, l.Login, l.HiredAt, l.IsActive);

    [HttpGet]
    public async Task<List<LibrarianDto>> GetAll(bool activeOnly = false)
    {
        var query = db.Librarians.AsQueryable();
        if (activeOnly)
            query = query.Where(l => l.IsActive);

        return await query.OrderBy(l => l.LastName).Select(ToDto).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LibrarianDto>> Get(int id)
    {
        var librarian = await db.Librarians.Where(l => l.LibrarianId == id).Select(ToDto).FirstOrDefaultAsync();
        return librarian is null ? NotFound() : librarian;
    }

    [HttpPost]
    public async Task<ActionResult<LibrarianDto>> Create(LibrarianInput input)
    {
        var librarian = new Librarian();
        Apply(librarian, input);
        db.Librarians.Add(librarian);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = librarian.LibrarianId },
            await db.Librarians.Where(l => l.LibrarianId == librarian.LibrarianId).Select(ToDto).FirstAsync());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, LibrarianInput input)
    {
        var librarian = await db.Librarians.FindAsync(id);
        if (librarian is null)
            return NotFound();

        Apply(librarian, input);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Librarians.Where(l => l.LibrarianId == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : NoContent();
    }

    private static void Apply(Librarian librarian, LibrarianInput input)
    {
        librarian.LastName = input.LastName;
        librarian.FirstName = input.FirstName;
        librarian.MiddleName = input.MiddleName;
        librarian.Position = input.Position;
        librarian.Login = input.Login;
        librarian.IsActive = input.IsActive;
    }
}
