namespace GefahrgutRechner.Models;

// Genau ein Eintrag beschreibt die aktuell installierten Stammdaten.
public class BamImport
{
    public int Id { get; set; } = 1;
    public int AdrYear { get; set; }
    public required string CsvSha256 { get; set; }
    public DateTime ImportedAtUtc { get; set; }
    public int RecordCount { get; set; }
    public bool FromDownload { get; set; }
    public DateTime? LastModifiedUtc { get; set; }
}
