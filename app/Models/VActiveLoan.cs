using System;
using System.Collections.Generic;

namespace LibraryApi.Models;

public class VActiveLoan
{
    public int? LoanId { get; set; }

    public string? CardNumber { get; set; }

    public string? ReaderName { get; set; }

    public string? BookTitle { get; set; }

    public string? LibrarianName { get; set; }

    public DateOnly? IssuedAt { get; set; }

    public DateOnly? DueDate { get; set; }

    public int? DaysOverdue { get; set; }

    public decimal? CurrentFine { get; set; }
}
