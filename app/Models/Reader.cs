using System;
using System.Collections.Generic;

namespace LibraryApi.Models;

public class Reader
{
    public int ReaderId { get; set; }

    public string CardNumber { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string FirstName { get; set; } = null!;

    public string? MiddleName { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public DateOnly RegisteredAt { get; set; }

    public bool IsBlocked { get; set; }

    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
}
