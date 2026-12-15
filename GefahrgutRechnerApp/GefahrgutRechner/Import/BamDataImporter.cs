using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace GefahrgutRechner.Import;

public class BamDataImporter(AdrDbContext dbContext)
{
    public async Task<int> ImportAsync(string filePath)
    {
        var data = await BamDataset.ReadFileAsync(filePath);
        var result = await ReplaceAsync(data, DateTime.Today);
        return result.RecordCount;
    }

    internal async Task<BamImport> ReplaceAsync(BamDataset data, DateTime today)
    {
        if (dbContext.ChangeTracker.HasChanges())
            throw new InvalidOperationException("Es gibt noch nicht gespeicherte Änderungen.");

        // Auch vor einem erneuten Versuch dürfen keine alten Entitäten mit denselben IDs angehängt sein.
        dbContext.ChangeTracker.Clear();
        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var current = await dbContext.BamImports.AsNoTracking().SingleOrDefaultAsync();
        if (current != null)
            data.ValidateCompleteness();

        if (data.AdrYear > today.Year || data.AdrYear < current?.AdrYear ||
            (current?.AdrYear == data.AdrYear && current.FromDownload && !data.FromDownload &&
             current.CsvSha256 != data.CsvSha256) ||
            (current?.AdrYear == data.AdrYear && data.LastModifiedUtc < current.LastModifiedUtc))
            throw new InvalidDataException("Dieser Datenstand darf den aktiven Bestand nicht ersetzen.");

        var metadata = new BamImport
        {
            AdrYear = data.AdrYear,
            CsvSha256 = data.CsvSha256,
            RecordCount = data.RecordCount,
            ImportedAtUtc = DateTime.UtcNow,
            FromDownload = data.FromDownload,
            LastModifiedUtc = data.LastModifiedUtc
        };

        try
        {
            await dbContext.DangerousGoods.ExecuteDeleteAsync();
            dbContext.DangerousGoods.AddRange(data.Goods);
            if (current is null)
                dbContext.BamImports.Add(metadata);
            else
                dbContext.BamImports.Update(metadata);

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
            return metadata;
        }
        finally
        {
            dbContext.ChangeTracker.Clear();
        }
    }
}
