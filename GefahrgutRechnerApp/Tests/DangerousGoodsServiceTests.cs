using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Tests;

public class DangerousGoodsServiceTests
{
    [Fact]
    public async Task SearchByUnNumberAsync_ReturnsMatchingGoods()
    {
        using var connection =
            new SqliteConnection("DataSource=:memory:");

        await connection.OpenAsync();

        var options =
            new DbContextOptionsBuilder<AdrDbContext>()
                .UseSqlite(connection)
                .Options;

        await using var context = new AdrDbContext(options);

        await context.Database.EnsureCreatedAsync();

        context.DangerousGoods.AddRange(
            new DangerousGood
            {
                UnNumber = "1090",
                SequenceNumber = 1,
                Name = "ACETON",
                HazardClass = "3",
                PackingGroup = "II",
                TransportCategory = 2,
                CalculationFactor = 3,
                AdrVersion = "2025"
            },
            new DangerousGood
            {
                UnNumber = "1263",
                SequenceNumber = 1,
                Name = "FARBE",
                PackingGroup = "I",
                TransportCategory = 1,
                CalculationFactor = 50,
                AdrVersion = "2025"
            });

        await context.SaveChangesAsync();

        var service =
            new DangerousGoodsService(context);

        var result =
            await service.SearchByUnNumberAsync("UN 1090");

        Assert.Single(result);
        Assert.Equal("1090", result[0].UnNumber);
        Assert.Equal("ACETON", result[0].Name);
        Assert.Equal(3m, result[0].CalculationFactor);
    }

    [Fact]
    public async Task SearchByNameAsync_ReturnsMatchingGoods()
    {
        using var connection =
            new SqliteConnection("DataSource=:memory:");

        await connection.OpenAsync();

        var options =
            new DbContextOptionsBuilder<AdrDbContext>()
                .UseSqlite(connection)
                .Options;

        await using var context = new AdrDbContext(options);

        await context.Database.EnsureCreatedAsync();

        context.DangerousGoods.AddRange(
            new DangerousGood
            {
                UnNumber = "1090",
                SequenceNumber = 1,
                Name = "ACETON",
                TransportCategory = 2,
                CalculationFactor = 3,
                AdrVersion = "2025"
            },
            new DangerousGood
            {
                UnNumber = "1263",
                SequenceNumber = 1,
                Name = "FARBE",
                TransportCategory = 1,
                CalculationFactor = 50,
                AdrVersion = "2025"
            });

        await context.SaveChangesAsync();

        var service =
            new DangerousGoodsService(context);

        var result =
            await service.SearchByNameAsync("Aceton");

        Assert.Single(result);
        Assert.Equal("1090", result[0].UnNumber);
        Assert.Equal("ACETON", result[0].Name);


    }
    [Theory]
    [InlineData("1090")]
    [InlineData("UN 1090")]
    [InlineData("un 1090")]
    public async Task SearchByUnNumberAsync_NormalizesInput(string input)
    {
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

        context.DangerousGoods.Add(
            new DangerousGood
            {
                UnNumber = "1090",
                SequenceNumber = 1,
                Name = "ACETON",
                AdrVersion = "2025"
            });

        await context.SaveChangesAsync();

        var service =
            new DangerousGoodsService(context);

        var result =
            await service.SearchByUnNumberAsync(input);

        Assert.Single(result);
    }
}