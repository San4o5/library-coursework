using System;
using System.Collections.Generic;

namespace LibraryApi.Models;

public class Librarian
{
    public int LibrarianId { get; set; }

    public string LastName { get; set; } = null!;

    public string FirstName { get; set; } = null!;

    public string? MiddleName { get; set; }

    public string Position { get; set; } = null!;

    public string Login { get; set; } = null!;

    public DateOnly HiredAt { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
}
