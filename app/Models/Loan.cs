using System;
using System.Collections.Generic;

namespace LibraryApi.Models;

public class Loan
{
    public int LoanId { get; set; }

    public int BookId { get; set; }

    public int ReaderId { get; set; }

    public int LibrarianId { get; set; }

    public DateOnly IssuedAt { get; set; }

    public DateOnly DueDate { get; set; }

    public DateOnly? ReturnedAt { get; set; }

    public decimal FineAmount { get; set; }

    public bool FinePaid { get; set; }

    public virtual Book Book { get; set; } = null!;

    public virtual Librarian Librarian { get; set; } = null!;

    public virtual Reader Reader { get; set; } = null!;
}
