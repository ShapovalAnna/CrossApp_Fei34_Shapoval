namespace Infrastructure.Persistence;

// Рядок таблиці Books. Це модель зберігання, а не доменна сутність:
// публічні сетери й навігація потрібні EF.
public sealed class BookRow
{
    public string Id { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int Year { get; set; }
    public int CopiesCount { get; set; }               // поточна кількість примірників (Book.Copies)
    public List<CopyRow> CopyRows { get; set; } = [];  // навігація 1:N
}