using System.Linq.Expressions;
using LibraryApi.Data;
using LibraryApi.Dtos;
using LibraryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/readers")]
public class ReadersController(LibraryContext db) : ControllerBase
{
    private static readonly Expression<Func<Reader, ReaderDto>> ToDto =
        r => new ReaderDto(
            r.ReaderId, r.CardNumber, r.LastName, r.FirstName, r.MiddleName, r.BirthDate,
            r.Phone, r.Email, r.Address, r.RegisteredAt, r.IsBlocked,
            LibraryContext.ReaderActiveLoans(r.ReaderId),
            LibraryContext.ReaderDebt(r.ReaderId));

    [HttpGet]
    public async Task<List<ReaderDto>> GetAll(string? search, bool? blocked)
    {
        var query = db.Readers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(r => EF.Functions.ILike(r.LastName, $"%{search}%")
                                  || EF.Functions.ILike(r.FirstName, $"%{search}%")
                                  || EF.Functions.ILike(r.CardNumber, $"%{search}%"));
        if (blocked.HasValue)
            query = query.Where(r => r.IsBlocked == blocked);

        return await query.OrderBy(r => r.LastName).ThenBy(r => r.FirstName).Select(ToDto).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReaderDto>> Get(int id)
    {
        var reader = await db.Readers.Where(r => r.ReaderId == id).Select(ToDto).FirstOrDefaultAsync();
        return reader is null ? NotFound() : reader;
    }

    [HttpGet("{id:int}/loans")]
    public async Task<List<LoanDto>> GetLoans(int id) =>
        await db.Loans.Where(l => l.ReaderId == id)
            .OrderByDescending(l => l.IssuedAt)
            .Select(LoansController.ToDto)
            .ToListAsync();

    [HttpPost]
    public async Task<ActionResult<ReaderDto>> Create(ReaderInput input)
    {
        var reader = new Reader();
        Apply(reader, input);
        db.Readers.Add(reader);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = reader.ReaderId },
            await db.Readers.Where(r => r.ReaderId == reader.ReaderId).Select(ToDto).FirstAsync());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ReaderInput input)
    {
        var reader = await db.Readers.FindAsync(id);
        if (reader is null)
            return NotFound();

        Apply(reader, input);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Readers.Where(r => r.ReaderId == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : NoContent();
    }

    private static void Apply(Reader reader, ReaderInput input)
    {
        reader.LastName = input.LastName;
        reader.FirstName = input.FirstName;
        reader.MiddleName = input.MiddleName;
        reader.BirthDate = input.BirthDate;
        reader.Phone = input.Phone;
        reader.Email = input.Email;
        reader.Address = input.Address;
        reader.IsBlocked = input.IsBlocked;
    }
}
