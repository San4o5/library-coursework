namespace LibraryApi.Models;

public class BookSearchResult
{
    public int BookId { get; set; }
    public string Title { get; set; } = null!;
    public string? Authors { get; set; }
    public string Genre { get; set; } = null!;
    public short? PublishYear { get; set; }
    public int AvailableCopies { get; set; }
    public int TotalCopies { get; set; }
}
