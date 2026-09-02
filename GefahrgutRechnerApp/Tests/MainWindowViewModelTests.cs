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

        var service = new DangerousGoodsService(context);
        var calculationService = new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(service, calculationService);

        var cargoItem = new CargoItem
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
        };

        var secondCargoItem = new CargoItem
        {
            DangerousGood = new DangerousGood
            {
                UnNumber = "1263",
                Name = "FARBE",
                TransportCategory = 3,
                CalculationFactor = 1,
                AdrVersion = "2025"
            },
            PackageCount = 2,
            QuantityPerPackage = 100
        };

        viewModel.CargoItems.Add(
            new CargoItemViewModel(cargoItem, calculationService));

        viewModel.CargoItems.Add(
            new CargoItemViewModel(secondCargoItem, calculationService));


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
        var calculationService = new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(service, calculationService);

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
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
                },
                calculationService));

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
                new CargoItem
                {
                    DangerousGood = new DangerousGood
                    {
                        UnNumber = "1100",
                        Name = "TESTSTOFF",
                        TransportCategory = 2,
                        CalculationFactor = 3,
                        AdrVersion = "2025"
                    },
                    PackageCount = 1,
                    QuantityPerPackage = 100
                },
                calculationService));

        
        var category2 =
            viewModel.CategorySummaries.Single();

        Assert.Equal(2, category2.TransportCategory);
        Assert.Equal(600m, category2.Points);
        Assert.Equal(600m, viewModel.TotalPoints);
    }

    [Fact]
    public async Task RemoveCargoItem_RemovesSelectedItemAndUpdatesTotals()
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

        var service = new DangerousGoodsService(context);
        var calculationService = new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(service, calculationService);

        var item1 = new CargoItem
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
        };

        var item2 = new CargoItem
        {
            DangerousGood = new DangerousGood
            {
                UnNumber = "1263",
                Name = "FARBE",
                TransportCategory = 3,
                CalculationFactor = 1,
                AdrVersion = "2025"
            },
            PackageCount = 2,
            QuantityPerPackage = 100
        };

        var item1ViewModel =
            new CargoItemViewModel(item1, calculationService);

        var item2ViewModel =
            new CargoItemViewModel(item2, calculationService);

        viewModel.CargoItems.Add(item1ViewModel);
        viewModel.CargoItems.Add(item2ViewModel);

        Assert.Equal(500m, viewModel.TotalPoints);

        viewModel.SelectedCargoItem = item1ViewModel;

        viewModel.RemoveCargoItemCommand.Execute(null);

        Assert.Single(viewModel.CargoItems);

        Assert.DoesNotContain(
            item1ViewModel,
            viewModel.CargoItems);

        Assert.Contains(
            item2ViewModel,
            viewModel.CargoItems);

        Assert.Equal(200m, viewModel.TotalPoints);

        var summaries =
            viewModel.CategorySummaries.ToList();

        Assert.Single(summaries);

        Assert.Equal(
            3,
            summaries[0].TransportCategory);

        Assert.Equal(
            200m,
            summaries[0].Points);

        Assert.Null(viewModel.SelectedCargoItem);
    }

    [Fact]
    public async Task RemoveCargoItem_WithNoSelection_DoesNothing()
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

        var service = new DangerousGoodsService(context);
        var calculationService = new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(service, calculationService);

        var item = new CargoItem
        {
            DangerousGood = new DangerousGood
            {
                UnNumber = "1090",
                Name = "ACETON",
                TransportCategory = 2,
                CalculationFactor = 3,
                AdrVersion = "2025"
            },
            PackageCount = 1,
            QuantityPerPackage = 100
        };

        viewModel.CargoItems.Add(
            new CargoItemViewModel(item, calculationService));

        viewModel.RemoveCargoItemCommand.Execute(null);

        Assert.Single(viewModel.CargoItems);
        Assert.Equal(300m, viewModel.TotalPoints);
    }

    [Theory]
    [InlineData(999, true)]
    [InlineData(1000, true)]
    [InlineData(1001, false)]
    public async Task IsWithinLimit_ReturnsExpectedResult(
    decimal points,
    bool expected)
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

        var service = new DangerousGoodsService(context);
        var calculationService = new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(service, calculationService);

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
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
                    PackageCount = 1,
                    QuantityPerPackage = points
                },
                calculationService));

        Assert.Equal(expected, viewModel.IsWithinLimit);
    }

    [Fact]
    public async Task LimitStatus_WhenLimitExceeded_ShowsWarning()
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

        var service = new DangerousGoodsService(context);
        var calculationService = new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(service, calculationService);

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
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
                    PackageCount = 1,
                    QuantityPerPackage = 1001
                },
                calculationService));

        Assert.False(viewModel.IsWithinLimit);

        Assert.Contains(
            "Grenze überschritten",
            viewModel.LimitStatus);
    }

    [Fact]
    public async Task AddCargoItem_CategoryZero_SetsErrorMessageAndDoesNotAddItem()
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

        var dangerousGoodsService =
            new DangerousGoodsService(context);

        var calculationService =
            new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(
                dangerousGoodsService,
                calculationService);

        viewModel.SelectedDangerousGood =
            new DangerousGood
            {
                UnNumber = "9999",
                Name = "TESTSTOFF",
                TransportCategory = 0,
                CalculationFactor = null,
                AdrVersion = "2025"
            };

        viewModel.PackageCount = 1;
        viewModel.QuantityPerPackage = 10;

        viewModel.AddCargoItemCommand.Execute(null);

        Assert.Empty(viewModel.CargoItems);

        Assert.NotNull(viewModel.ErrorMessage);

        Assert.Contains(
            "Beförderungskategorie 0",
            viewModel.ErrorMessage);
    }

    [Fact]
    public async Task AddCargoItem_WithoutCalculationFactor_SetsErrorMessageAndDoesNotAddItem()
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

        var dangerousGoodsService =
            new DangerousGoodsService(context);

        var calculationService =
            new AdrCalculationService();

        var viewModel =
            new MainWindowViewModel(
                dangerousGoodsService,
                calculationService);

        viewModel.SelectedDangerousGood =
            new DangerousGood
            {
                UnNumber = "9998",
                Name = "TESTSTOFF",
                TransportCategory = 2,
                CalculationFactor = null,
                AdrVersion = "2025"
            };

        viewModel.PackageCount = 1;
        viewModel.QuantityPerPackage = 10;

        viewModel.AddCargoItemCommand.Execute(null);

        Assert.Empty(viewModel.CargoItems);

        Assert.NotNull(viewModel.ErrorMessage);

        Assert.Contains(
            "kein gültiger Multiplikator",
            viewModel.ErrorMessage);
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var connection =
            new SqliteConnection("DataSource=:memory:");

        connection.Open();

        var options =
            new DbContextOptionsBuilder<AdrDbContext>()
                .UseSqlite(connection)
                .Options;

        var context =
            new AdrDbContext(options);

        context.Database.EnsureCreated();

        var dangerousGoodsService =
            new DangerousGoodsService(context);

        var calculationService =
            new AdrCalculationService();

        return new MainWindowViewModel(
            dangerousGoodsService,
            calculationService);
    }

    private static DangerousGood CreateDangerousGood()
    {
        return new DangerousGood
        {
            UnNumber = "1090",
            Name = "ACETON",
            TransportCategory = 2,
            CalculationFactor = 3,
            AdrVersion = "2025"
        };
    }

    [Fact]
    public async Task AddCargoItem_WithoutSelectedGood_SetsErrorMessage()
    {
        var viewModel = CreateViewModel();

        viewModel.PackageCount = 1;
        viewModel.QuantityPerPackage = 10;

        viewModel.AddCargoItemCommand.Execute(null);

        Assert.Empty(viewModel.CargoItems);
        Assert.Equal(
            "Bitte zuerst ein Gefahrgut auswählen.",
            viewModel.ErrorMessage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AddCargoItem_WithInvalidPackageCount_SetsErrorMessage(
    int packageCount)
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedDangerousGood = CreateDangerousGood();
        viewModel.PackageCount = packageCount;
        viewModel.QuantityPerPackage = 10;

        viewModel.AddCargoItemCommand.Execute(null);

        Assert.Empty(viewModel.CargoItems);

        Assert.Equal(
            "Die Anzahl der Verpackungen muss größer als 0 sein.",
            viewModel.ErrorMessage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AddCargoItem_WithInvalidQuantity_SetsErrorMessage(
    decimal quantity)
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedDangerousGood = CreateDangerousGood();
        viewModel.PackageCount = 1;
        viewModel.QuantityPerPackage = quantity;

        viewModel.AddCargoItemCommand.Execute(null);

        Assert.Empty(viewModel.CargoItems);

        Assert.Equal(
            "Die Menge je Verpackung muss größer als 0 sein.",
            viewModel.ErrorMessage);
    }
}