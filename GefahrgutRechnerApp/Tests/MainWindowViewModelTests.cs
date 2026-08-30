using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using GefahrgutRechner.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Tests;

public class MainWindowViewModelTests
{
    [Fact]
    public async Task CategorySummaries_ContainsOnlyUsedCategories()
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

        var service =
            new DangerousGoodsService(context);

        var viewModel =
            new MainWindowViewModel(service);

        viewModel.CargoItems.Add(
            new CargoItem
            {
                DangerousGood = new DangerousGood
                {
                    UnNumber = "1090",
                    Name = "ACETON",
                    TransportCategory = 2,
                    CalculationFactor = 3,
                    AdrVersion = "2025"
                },
                PackageCount = 4,
                QuantityPerPackage = 25
            });

        viewModel.CargoItems.Add(
            new CargoItem
            {
                DangerousGood = new DangerousGood
                {
                    UnNumber = "9999",
                    Name = "TESTSTOFF",
                    TransportCategory = 3,
                    CalculationFactor = 1,
                    AdrVersion = "2025"
                },
                PackageCount = 2,
                QuantityPerPackage = 100
            });

        var summaries =
            viewModel.CategorySummaries.ToList();

        Assert.Equal(2, summaries.Count);

        Assert.Contains(
            summaries,
            x => x.TransportCategory == 2
                 && x.Points == 300m);

        Assert.Contains(
            summaries,
            x => x.TransportCategory == 3
                 && x.Points == 200m);

        Assert.DoesNotContain(
            summaries,
            x => x.TransportCategory == 1);

        Assert.DoesNotContain(
            summaries,
            x => x.TransportCategory == 4);

        Assert.Equal(500m, viewModel.TotalPoints);
    }

    [Fact]
    public async Task CategorySummaries_SumsItemsOfSameCategory()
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

        var service =
            new DangerousGoodsService(context);

        var viewModel =
            new MainWindowViewModel(service);

        viewModel.CargoItems.Add(
            new CargoItem
            {
                DangerousGood = new DangerousGood
                {
                    UnNumber = "1090",
                    Name = "ACETON",
                    TransportCategory = 2,
                    CalculationFactor = 3,
                    AdrVersion = "2025"
                },
                PackageCount = 2,
                QuantityPerPackage = 50
            });

        viewModel.CargoItems.Add(
            new CargoItem
            {
                DangerousGood = new DangerousGood
                {
                    UnNumber = "1263",
                    Name = "FARBE",
                    TransportCategory = 2,
                    CalculationFactor = 3,
                    AdrVersion = "2025"
                },
                PackageCount = 1,
                QuantityPerPackage = 100
            });

        var category2 =
            viewModel.CategorySummaries.Single();

        Assert.Equal(2, category2.TransportCategory);
        Assert.Equal(600m, category2.Points);
        Assert.Equal(600m, viewModel.TotalPoints);
    }
}