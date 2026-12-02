using System.Linq.Expressions;
using LibraryApi.Data;
using LibraryApi.Dtos;
using LibraryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/genres")]
public class GenresController(LibraryContext db) : ControllerBase
{
    private static readonly Expression<Func<Genre, GenreDto>> ToDto =
        g => new GenreDto(g.GenreId, g.Name, g.Description, g.Books.Count);

    [HttpGet]
    public async Task<List<GenreDto>> GetAll() =>
        await db.Genres.OrderBy(g => g.Name).Select(ToDto).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GenreDto>> Get(int id)
    {
        var genre = await db.Genres.Where(g => g.GenreId == id).Select(ToDto).FirstOrDefaultAsync();
        return genre is null ? NotFound() : genre;
    }

    [HttpPost]
    public async Task<ActionResult<GenreDto>> Create(GenreInput input)
    {
        var genre = new Genre { Name = input.Name, Description = input.Description };
        db.Genres.Add(genre);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = genre.GenreId },
            new GenreDto(genre.GenreId, genre.Name, genre.Description, 0));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, GenreInput input)
    {
        var genre = await db.Genres.FindAsync(id);
        if (genre is null)
            return NotFound();

        genre.Name = input.Name;
        genre.Description = input.Description;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Genres.Where(g => g.GenreId == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : NoContent();
    }
}
