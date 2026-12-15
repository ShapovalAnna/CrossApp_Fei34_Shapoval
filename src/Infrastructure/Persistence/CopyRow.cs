namespace Infrastructure.Persistence;

// Рядок таблиці Copies: окремий примірник книги (інвентарний номер, стан, чи виданий).
public sealed class CopyRow
{
    public int Id { get; set; }
    public string BookId { get; set; } = "";           // зовнішній ключ
    public string InventoryNumber { get; set; } = "";
    public string Condition { get; set; } = "";
    public bool IsIssued { get; set; }
    public BookRow Book { get; set; } = null!;
}