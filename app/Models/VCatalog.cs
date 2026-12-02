using System;
using System.Collections.Generic;

namespace LibraryApi.Models;

public class VCatalog
{
    public int? BookId { get; set; }

    public string? Title { get; set; }

    public string? Authors { get; set; }

    public string? Genre { get; set; }

    public string? Publisher { get; set; }

    public short? PublishYear { get; set; }

    public int? TotalCopies { get; set; }

    public int? AvailableCopies { get; set; }

    public bool? IsAvailable { get; set; }
}
