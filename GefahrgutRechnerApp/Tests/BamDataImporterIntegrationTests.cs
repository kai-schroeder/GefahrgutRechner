using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;

namespace Tests;

public class BamDataImporterIntegrationTests
{
    [Fact]
    public async Task ImportAsync_ImportsCompleteBamAdrDataset()
    {
        var zipPath = Path.Combine(
            AppContext.BaseDirectory,
            "TestData",
            "dgg-daten-adr-un.zip");

        Assert.True(
            File.Exists(zipPath),
            $"BAM-Testdatei wurde nicht gefunden: {zipPath}");

        var tempDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        Directory.CreateDirectory(tempDirectory);

        try
        {
            ZipFile.ExtractToDirectory(
                zipPath,
                tempDirectory);

            var bamFile = Directory
                .GetFiles(
                    tempDirectory,
                    "ADR25_csv.txt",
                    SearchOption.AllDirectories)
                .Single();

            using var connection =
                new SqliteConnection("DataSource=:memory:");

            await connection.OpenAsync();

            var options =
                new DbContextOptionsBuilder<AdrDbContext>()
                    .UseSqlite(connection)
                    .Options;

            await using var context =
                new AdrDbContext(options);

            await context.Database.EnsureCreatedAsync();

            var importer =
                new BamDataImporter(context);

            var importedCount =
                await importer.ImportAsync(bamFile);

            Assert.Equal(3374, importedCount);

            var databaseCount =
                await context.DangerousGoods.CountAsync();

            Assert.Equal(3374, databaseCount);

            var acetone = await context.DangerousGoods.SingleAsync(x =>
                x.UnNumber == "1090");

            Assert.Equal("ACETON", acetone.Name);
            Assert.Equal(2, acetone.TransportCategory);
            Assert.Equal(3m, acetone.CalculationFactor);

            var paints = await context.DangerousGoods.Where(x => x.UnNumber == "1263").ToListAsync();

            Assert.True(paints.Count > 1);

            Assert.Contains(
                paints,
                x => x.CalculationFactor == 50m);

            Assert.Contains(
                paints,
                x => x.CalculationFactor == 3m);

            Assert.Contains(
                paints,
                x => x.CalculationFactor == 1m);
        }
        finally
        {
            Directory.Delete(
                tempDirectory,
                recursive: true);
        }
    }
}