using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Tests;

public class BamDataImporterIntegrationTests
{
    [Fact]
    public async Task ImportAsync_ImportsCompleteBamAdrDataset()
    {
        var bamFile = Path.Combine(AppContext.BaseDirectory, "DataImport", "ADR25_csv.txt");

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

        // UN 1090 - ACETON
        var acetone = await context.DangerousGoods
            .SingleAsync(x => x.UnNumber == "1090");

        Assert.Equal("ACETON", acetone.Name);
        Assert.Equal("3", acetone.HazardClass);
        Assert.Equal("F1", acetone.ClassificationCode);
        Assert.Equal("II", acetone.PackingGroup);
        Assert.Equal(2, acetone.TransportCategory);
        Assert.Equal(3m, acetone.CalculationFactor);

        // UN 1263 - verschiedene Varianten
        var paints = await context.DangerousGoods
            .Where(x => x.UnNumber == "1263")
            .ToListAsync();

        Assert.True(paints.Count > 1);

        Assert.Contains(
            paints,
            x => x.PackingGroup == "I"
                 && x.TransportCategory == 1
                 && x.CalculationFactor == 50m);

        Assert.Contains(
            paints,
            x => x.PackingGroup == "II"
                 && x.TransportCategory == 2
                 && x.CalculationFactor == 3m);

        Assert.Contains(
            paints,
            x => x.PackingGroup == "III"
                 && x.TransportCategory == 3
                 && x.CalculationFactor == 1m);
    }
}
