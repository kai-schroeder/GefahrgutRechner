using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace GefahrgutRechner.Import;

public class BamDatabaseInitializer(AdrDbContext dbContext, BamDataImporter importer, TimeProvider clock)
{
    public BamImport Current { get; private set; } = null!;
    private DateTime Today => clock.GetLocalNow().Date;

    public async Task<string?> InitializeAsync(string directory)
    {
        await dbContext.Database.MigrateAsync();
        var current = await dbContext.BamImports.AsNoTracking().SingleOrDefaultAsync();
        var file = Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "ADR??_csv.txt")
                .Select(path => (Path: path, Year: BamDataset.YearFromName(Path.GetFileName(path))))
                .Where(x => x.Year <= Today.Year)
                .OrderByDescending(x => x.Year)
                .FirstOrDefault()
            : default;

        if (current != null && current.AdrYear > Today.Year)
            throw new InvalidDataException($"ADR {current.AdrYear} liegt in der Zukunft. Bitte das Systemdatum prüfen.");

        bool complete = current != null && current.RecordCount == await dbContext.DangerousGoods.CountAsync();
        if (current != null && complete)
        {
            Current = current;
            // Die mitgelieferte Datei darf ein Online-Update beim Neustart nicht zurücksetzen.
            if (file.Path == null || current.AdrYear > file.Year ||
                (current.AdrYear == file.Year && current.FromDownload))
                return null;
        }

        if (file.Path == null)
            throw new InvalidDataException("Keine verwendbare ADR-Tabelle im Ordner DataImport gefunden.");

        try
        {
            var data = await BamDataset.ReadFileAsync(file.Path);
            if (!complete || current?.CsvSha256 != data.CsvSha256 || current.AdrYear != data.AdrYear)
                await InstallAsync(data);
            return null;
        }
        catch (Exception ex) when (complete && ex is InvalidDataException or IOException or
                                   CsvHelper.CsvHelperException or DbUpdateException)
        {
            return $"Die lokale Aktualisierung ist fehlgeschlagen. ADR {Current.AdrYear} bleibt aktiv.\n{ex.Message}";
        }
    }

    public string? GetUpdateBlockReason(BamDataset data)
    {
        data.ValidateCompleteness();
        if (data.AdrYear > Today.Year)
            return $"ADR {data.AdrYear} kann ab 01.01.{data.AdrYear} übernommen werden. Bitte dann erneut prüfen.";
        if (data.AdrYear < Current.AdrYear ||
            (data.AdrYear == Current.AdrYear && data.LastModifiedUtc < Current.LastModifiedUtc))
            return "Die BAM-Datei ist älter als der installierte Datenstand.";
        if (data.AdrYear == Current.AdrYear && data.CsvSha256 == Current.CsvSha256)
            return "Die installierte ADR-Tabelle stimmt mit dem BAM-Download überein.";
        return null;
    }

    public async Task InstallAsync(BamDataset data)
    {
        data.ValidateCompleteness();
        Current = await importer.ReplaceAsync(data, Today);
    }
}
