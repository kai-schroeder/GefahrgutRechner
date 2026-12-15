using System.IO;
using System.IO.Compression;
using System.Net.Http;

namespace GefahrgutRechner.Import;

public sealed class BamDownloadService(HttpClient client)
{
    public const string DownloadUrl = "https://tes.bam.de/fileadmin/TES/DE/Downloads/dgg-daten-adr-un.zip";

    public async Task<BamDataset> DownloadAsync(CancellationToken cancellationToken = default)
    {
        using var response = await client.GetAsync(DownloadUrl, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var candidates = zip.Entries.Where(e => BamDataset.YearFromName(e.Name) != null).ToList();
        if (candidates.Count != 1)
            throw new InvalidDataException("Im BAM-Archiv wurde keine eindeutige ADR-Tabelle gefunden.");

        var entry = candidates[0];
        if (entry.Length is <= 0 or > BamDataset.MaxCsvBytes)
            throw new InvalidDataException("Ungültige Größe der ADR-Tabelle.");

        // Keine Dateipfade aus dem ZIP auf die Festplatte übernehmen.
        using var stream = entry.Open();
        var csv = new byte[entry.Length];
        stream.ReadExactly(csv);
        if (stream.ReadByte() != -1)
            throw new InvalidDataException("Die Länge der ADR-Tabelle stimmt nicht mit dem ZIP-Eintrag überein.");

        return new BamDataset(BamDataset.YearFromName(entry.Name)!.Value, csv, true,
            response.Content.Headers.LastModified?.UtcDateTime);
    }
}
