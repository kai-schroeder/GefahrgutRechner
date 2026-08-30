using CsvHelper;
using CsvHelper.Configuration;
using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.IO;
using System.Text;

namespace GefahrgutRechner.Import;

public class BamDataImporter
{
    private readonly AdrDbContext _dbContext;

    public BamDataImporter(AdrDbContext dbContext)
    {
        _dbContext = dbContext;
    }



    public async Task EnsureBamDataImportedAsync(string filePath)
    {
        if (await _dbContext.DangerousGoods.AnyAsync())
        {
            return;
        }

        await ImportAsync(filePath);
    }

    public async Task<int> ImportAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "BAM-Datendatei wurde nicht gefunden.",
                filePath);
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var encoding = Encoding.GetEncoding(1252);

        using var reader = new StreamReader(filePath, encoding);

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = "\t",
            HeaderValidated = null,
            MissingFieldFound = null,
            BadDataFound = null
        };

        using var csv = new CsvReader(reader, config);

        var records = csv.GetRecords<BamAdrRecord>();

        var dangerousGoods = new List<DangerousGood>();

        foreach (var record in records)
        {
            if (string.IsNullOrWhiteSpace(record.UnNumber))
            {
                continue;
            }

            var dangerousGood = new DangerousGood
            {
                UnNumber = record.UnNumber.Trim(),
                SequenceNumber = record.SequenceNumber,
                Name = string.IsNullOrWhiteSpace(record.Name) ? null : record.Name.Trim(),
                Specification = record.Specification?.Trim(),
                HazardClass = record.HazardClass?.Trim(),
                ClassificationCode =
                    record.ClassificationCode?.Trim(),
                PackingGroup = record.PackingGroup?.Trim(),

                TransportCategory =
                    ParseTransportCategory(
                        record.TransportCategory),

                CalculationFactor =
                    record.CalculationFactor,

                AdrVersion = "2025"
            };

            dangerousGoods.Add(dangerousGood);
        }

        _dbContext.DangerousGoods.AddRange(dangerousGoods);

        await _dbContext.SaveChangesAsync();

        return dangerousGoods.Count;
    }

    private static int? ParseTransportCategory(string? value)
    {
        if (int.TryParse(value, out var category))
        {
            return category;
        }

        return null;
    }
}