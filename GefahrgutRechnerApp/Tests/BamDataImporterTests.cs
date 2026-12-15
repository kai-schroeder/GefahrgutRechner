using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace Tests;

public class BamDataImporterTests
{
    [Fact]
    public async Task ImportAsync_ImportsBamRecordsCorrectly()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        using var connection =
            new SqliteConnection("DataSource=:memory:");

        await connection.OpenAsync();

        var options =
            new DbContextOptionsBuilder<AdrDbContext>()
                .UseSqlite(connection)
                .Options;

        await using var context = new AdrDbContext(options);

        await context.Database.EnsureCreatedAsync();

        var directory = Directory.CreateTempSubdirectory();
        var tempFile = Path.Combine(directory.FullName, "ADR25_csv.txt");

        try
        {
            var content =
                "S_UNNR\tN_LFDNR\tS_NAME\tS_SPEZIFIKATION\tS_KLASSE\tS_KLASSIFIZIERUNGSCODE\tS_VP_GRUPPE\tS_BEFOERDERUNGSKATEGORIE\tN_MULTIPLIKATOR\n" +
                "1090\t1\tACETON\t\t3\tF1\tII\t2\t3\n" +
                "1263\t2\tFARBE\tentzündbar\t3\tF1\tII\t2\t3\n";

            await File.WriteAllTextAsync(
                tempFile,
                content,
                Encoding.GetEncoding(1252));

            var importer = new BamDataImporter(context);

            var importedCount =
                await importer.ImportAsync(tempFile);

            Assert.Equal(2, importedCount);

            var acetone = await context.DangerousGoods
                .SingleAsync(x => x.UnNumber == "1090");

            Assert.Equal("ACETON", acetone.Name);
            Assert.Equal("3", acetone.HazardClass);
            Assert.Equal("F1", acetone.ClassificationCode);
            Assert.Equal("II", acetone.PackingGroup);
            Assert.Equal(2, acetone.TransportCategory);
            Assert.Equal(3m, acetone.CalculationFactor);
            Assert.Equal("2025", acetone.AdrVersion);

            var paint = await context.DangerousGoods
                .SingleAsync(x =>
                    x.UnNumber == "1263" &&
                    x.SequenceNumber == 2);

            Assert.Equal("FARBE", paint.Name);
            Assert.Equal("entzündbar", paint.Specification);
        }
        finally
        {
            File.Delete(tempFile);
            directory.Delete();
        }
    }
}
