using System.Linq.Expressions;
using LibraryApi.Data;
using LibraryApi.Dtos;
using LibraryApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryApi.Controllers;

[ApiController]
[Route("api/loans")]
public class LoansController(LibraryContext db) : ControllerBase
{
    internal static readonly Expression<Func<Loan, LoanDto>> ToDto =
        l => new LoanDto(
            l.LoanId, l.BookId, l.Book.Title, l.ReaderId, l.Reader.CardNumber,
            l.Reader.LastName + " " + l.Reader.FirstName,
            l.Librarian.LastName + " " + l.Librarian.FirstName,
            l.IssuedAt, l.DueDate, l.ReturnedAt, l.FineAmount, l.FinePaid);

    [HttpGet]
    public async Task<List<LoanDto>> GetAll(LoanStatus status = LoanStatus.All)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var query = status switch
        {
            LoanStatus.Active   => db.Loans.Where(l => l.ReturnedAt == null),
            LoanStatus.Overdue  => db.Loans.Where(l => l.ReturnedAt == null && l.DueDate < today),
            LoanStatus.Returned => db.Loans.Where(l => l.ReturnedAt != null),
            _                   => db.Loans
        };

        return await query.OrderByDescending(l => l.IssuedAt).ThenByDescending(l => l.LoanId)
            .Select(ToDto).ToListAsync();
    }

    [HttpGet("active")]
    public async Task<List<VActiveLoan>> GetActive() =>
        await db.VActiveLoans.OrderByDescending(v => v.DaysOverdue).ThenBy(v => v.DueDate).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanDto>> Get(int id)
    {
        var loan = await db.Loans.Where(l => l.LoanId == id).Select(ToDto).FirstOrDefaultAsync();
        return loan is null ? NotFound() : loan;
    }

    [HttpPost("issue")]
    public async Task<ActionResult<LoanDto>> Issue(IssueRequest request)
    {
        var result = await db.Database
            .SqlQuery<int>($"CALL issue_book({request.ReaderId}, {request.BookId}, {request.LibrarianId}, {request.Days}, NULL)")
            .ToListAsync();
        var loanId = result[0];

        return CreatedAtAction(nameof(Get), new { id = loanId },
            await db.Loans.Where(l => l.LoanId == loanId).Select(ToDto).FirstAsync());
    }

    [HttpPost("{id:int}/return")]
    public async Task<ReturnResult> Return(int id, DateOnly? returnDate)
    {
        var date = returnDate ?? DateOnly.FromDateTime(DateTime.Today);
        var result = await db.Database
            .SqlQuery<decimal>($"CALL return_book({id}, {date}, NULL)")
            .ToListAsync();
        return new ReturnResult(id, result[0]);
    }

    [HttpPost("{id:int}/pay-fine")]
    public async Task<IActionResult> PayFine(int id)
    {
        await db.Database.ExecuteSqlAsync($"CALL pay_fine({id})");
        return NoContent();
    }
}
