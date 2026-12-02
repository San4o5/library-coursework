using System;
using System.Collections.Generic;

namespace LibraryApi.Models;

public class Book
{
    public int BookId { get; set; }

    public string Title { get; set; } = null!;

    public string? Isbn { get; set; }

    public int GenreId { get; set; }

    public string? Publisher { get; set; }

    public short? PublishYear { get; set; }

    public short? Pages { get; set; }

    public int TotalCopies { get; set; }

    public int AvailableCopies { get; set; }

    public virtual Genre Genre { get; set; } = null!;

    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();

    public virtual ICollection<Author> Authors { get; set; } = new List<Author>();
}
