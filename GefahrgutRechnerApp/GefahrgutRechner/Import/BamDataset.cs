using CsvHelper;
using CsvHelper.Configuration;
using GefahrgutRechner.Models;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GefahrgutRechner.Import;

public sealed class BamDataset
{
    internal const int MaxCsvBytes = 10 * 1024 * 1024;
    public int AdrYear { get; }
    public string CsvSha256 { get; }
    public bool FromDownload { get; }
    public DateTime? LastModifiedUtc { get; }
    public int RecordCount => Goods.Count;
    public int MissingFactorCount => Goods.Count(x =>
        x.TransportCategory is 1 or 2 or 3 && x.CalculationFactor is null);
    internal List<DangerousGood> Goods { get; } = [];

    internal void ValidateCompleteness()
    {
        // Plausibilitätsgrenzen für den vollständigen UN-Datensatz (2025 und 2027 jeweils über 3300 Zeilen).
        if (RecordCount < 3000 || Goods.Count(x => x.CalculationFactor.HasValue) < 2800)
            throw new InvalidDataException("Die ADR-Tabelle erscheint unvollständig. Der Import wurde abgebrochen.");
    }

    internal static int? YearFromName(string name)
    {
        var match = Regex.Match(name, @"^ADR([0-9]{2})_csv\.txt\z", RegexOptions.IgnoreCase);
        return match.Success ? 2000 + int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;
    }

    public static async Task<BamDataset> ReadFileAsync(string path)
    {
        var year = YearFromName(Path.GetFileName(path))
            ?? throw new InvalidDataException("Der Dateiname muss dem Muster ADRJJ_csv.txt entsprechen.");
        if (new FileInfo(path).Length > MaxCsvBytes)
            throw new InvalidDataException("Die BAM-Datei ist zu groß.");

        return new BamDataset(year, await File.ReadAllBytesAsync(path), false, null);
    }

    internal BamDataset(int year, byte[] csvBytes, bool fromDownload, DateTime? lastModifiedUtc)
    {
        AdrYear = year;
        CsvSha256 = Convert.ToHexString(SHA256.HashData(csvBytes));
        FromDownload = fromDownload;
        LastModifiedUtc = lastModifiedUtc;

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var reader = new StreamReader(new MemoryStream(csvBytes), Encoding.GetEncoding(1252));
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = "\t",
            Mode = CsvMode.NoEscape,
            DetectColumnCountChanges = true,
            ExceptionMessagesContainRawData = false
        });

        var keys = new HashSet<(string, int)>();
        foreach (var record in csv.GetRecords<BamAdrRecord>())
        {
            var number = record.UnNumber?.Trim();
            var category = record.TransportCategory?.Trim() switch
            {
                null or "" or "-" => (int?)null,
                "0" or "1" or "2" or "3" or "4" => int.Parse(record.TransportCategory, CultureInfo.InvariantCulture),
                _ => throw new InvalidDataException("Unbekannte Beförderungskategorie im BAM-Datensatz.")
            };

            if (number is not { Length: 4 } || !number.All(char.IsAsciiDigit) ||
                record.SequenceNumber <= 0 || !keys.Add((number, record.SequenceNumber)))
                throw new InvalidDataException($"Ungültiger oder doppelter BAM-Schlüssel in Zeile {csv.Parser.Row}.");

            // Fehlende Faktoren bleiben gesperrt. Niemals einen Ersatzwert schätzen.
            if (record.CalculationFactor is decimal factor && (category, factor) is not
                ((1, 20 or 50) or (2, 3) or (3, 1) or (4, 0)))
                throw new InvalidDataException($"Unbekannte Kombination aus Kategorie und Faktor in Zeile {csv.Parser.Row}.");

            Goods.Add(new DangerousGood
            {
                UnNumber = number,
                SequenceNumber = record.SequenceNumber,
                Name = string.IsNullOrWhiteSpace(record.Name) ? null : record.Name.Trim(),
                Specification = record.Specification?.Trim(),
                HazardClass = record.HazardClass?.Trim(),
                ClassificationCode = record.ClassificationCode?.Trim(),
                PackingGroup = record.PackingGroup?.Trim(),
                TransportCategory = category,
                CalculationFactor = record.CalculationFactor,
                AdrVersion = year.ToString(CultureInfo.InvariantCulture)
            });
        }

        if (Goods.Count == 0)
            throw new InvalidDataException("Die BAM-Datei enthält keine Datensätze.");
    }
}
