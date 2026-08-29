using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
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

    public async Task<int> ImportAsync(string filePath)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var encoding = Encoding.GetEncoding(1252);

        using var reader = new StreamReader(filePath, encoding);

        var dangerousGoods = new List<DangerousGood>();

        var headerLine = await reader.ReadLineAsync();

        if (string.IsNullOrWhiteSpace(headerLine))
        {
            return 0;
        }

        var headerColumns = headerLine.Split('\t');
        var headerIndex = CreateHeaderIndex(headerColumns);

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = line.Split('\t');

            var unNumber = GetColumnValue(columns, headerIndex, "S_UNNR");

            if (string.IsNullOrWhiteSpace(unNumber))
            {
                continue;
            }

            var dangerousGood = new DangerousGood
            {
                UnNumber = unNumber,
                SequenceNumber = ParseSequenceNumber(GetColumnValue(columns, headerIndex, "N_LFDNR")),
                Name = GetColumnValue(columns, headerIndex, "S_NAME"),
                Specification = GetColumnValue(columns, headerIndex, "S_SPEZIFIKATION"),
                HazardClass = GetColumnValue(columns, headerIndex, "S_KLASSE"),
                ClassificationCode = GetColumnValue(columns, headerIndex, "S_KLASSIFIZIERUNGSCODE"),
                PackingGroup = GetColumnValue(columns, headerIndex, "S_VP_GRUPPE"),
                TransportCategory = ParseTransportCategory(GetColumnValue(columns, headerIndex, "S_BEFOERDERUNGSKATEGORIE")),
                CalculationFactor = ParseCalculationFactor(GetColumnValue(columns, headerIndex, "N_MULTIPLIKATOR")),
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

    private static int ParseSequenceNumber(string? value)
    {
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var sequenceNumber))
        {
            return sequenceNumber;
        }

        return 0;
    }

    private static decimal? ParseCalculationFactor(string? value)
    {
        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var factor))
        {
            return factor;
        }

        return null;
    }

    private static string? GetColumnValue(
        string[] columns,
        Dictionary<string, int> headerIndex,
        string columnName)
    {
        if (!headerIndex.TryGetValue(columnName, out var index))
        {
            return null;
        }

        return GetColumnValue(columns, index);
    }

    private static string? GetColumnValue(string[] columns, int index)
    {
        if (index >= columns.Length)
        {
            return null;
        }

        var value = columns[index].Trim();

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static Dictionary<string, int> CreateHeaderIndex(string[] headerColumns)
    {
        var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < headerColumns.Length; i++)
        {
            var header = headerColumns[i].Trim();

            if (!string.IsNullOrWhiteSpace(header) && !headerIndex.ContainsKey(header))
            {
                headerIndex[header] = i;
            }
        }

        return headerIndex;
    }
}