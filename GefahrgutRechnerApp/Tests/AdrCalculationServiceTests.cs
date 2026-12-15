using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using GefahrgutRechner.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Tests;

public class AdrCalculationServiceTests
{
    private readonly AdrCalculationService _service = new();

    [Fact]
    public void CalculateTotalQuantity_ReturnsCorrectValue()
    {
        var result = _service.CalculateTotalQuantity(
            packageCount: 4,
            quantityPerPackage: 25);

        Assert.Equal(100m, result);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(-1, 25)]
    [InlineData(4, 0)]
    [InlineData(4, -10)]
    public void CalculateTotalQuantity_WithInvalidValues_ReturnsZero(
        int packageCount,
        decimal quantityPerPackage)
    {
        var result = _service.CalculateTotalQuantity(
            packageCount,
            quantityPerPackage);

        Assert.Equal(0m, result);
    }

    [Fact]
    public void CalculatePoints_ReturnsCorrectValue()
    {
        var item = CreateCargoItem(
            category: 2,
            factor: 3,
            packageCount: 4,
            quantityPerPackage: 25);

        var result = _service.CalculatePoints(item);

        Assert.Equal(300m, result);
    }

    [Fact]
    public void CalculateTotalPoints_SumsAllItems()
    {
        var items = new[]
        {
            CreateCargoItem(2, 3, 4, 25),   // 300
            CreateCargoItem(3, 1, 2, 100)   // 200
        };

        var result = _service.CalculateTotalPoints(items);

        Assert.Equal(500m, result);
    }

    [Fact]
    public void CalculateCategorySummaries_GroupsByUsedCategories()
    {
        var items = new[]
        {
            CreateCargoItem(2, 3, 2, 50),   // 300
            CreateCargoItem(2, 3, 1, 100),  // 300
            CreateCargoItem(3, 1, 2, 100)   // 200
        };

        var summaries = _service
            .CalculateCategorySummaries(items)
            .ToList();

        Assert.Equal(2, summaries.Count);

        var category2 = summaries.Single(x =>
            x.TransportCategory == 2);

        var category3 = summaries.Single(x =>
            x.TransportCategory == 3);

        Assert.Equal(600m, category2.Points);
        Assert.Equal(200m, category3.Points);
    }

    [Theory]
    [InlineData(999, true)]
    [InlineData(1000, true)]
    [InlineData(1001, false)]
    public void IsWithinLimit_ReturnsExpectedResult(
        decimal points,
        bool expected)
    {
        var items = new[]
        {
            CreateCargoItem(
                category: 3,
                factor: 1,
                packageCount: 1,
                quantityPerPackage: points)
        };

        var result = _service.IsWithinLimit(items);

        Assert.Equal(expected, result);
    }

    private static CargoItem CreateCargoItem(
        int category,
        decimal factor,
        int packageCount,
        decimal quantityPerPackage)
    {
        return new CargoItem
        {
            DangerousGood = new DangerousGood
            {
                UnNumber = "9999",
                Name = "TESTSTOFF",
                TransportCategory = category,
                CalculationFactor = factor,
                AdrVersion = "2025"
            },
            PackageCount = packageCount,
            QuantityPerPackage = quantityPerPackage
        };
    }

    [Fact]
    public void CalculatePoints_CategoryZero_ThrowsInvalidOperationException()
    {
        var item = new CargoItem
        {
            DangerousGood = new DangerousGood
            {
                UnNumber = "9999",
                Name = "TESTSTOFF",
                TransportCategory = 0,
                CalculationFactor = null,
                AdrVersion = "2025"
            },
            PackageCount = 1,
            QuantityPerPackage = 10
        };

        var exception = Assert.Throws<InvalidOperationException>(
            () => _service.CalculatePoints(item));

        Assert.Contains(
            "Beförderungskategorie 0",
            exception.Message);
    }

    [Fact]
    public void CalculatePoints_WithoutCalculationFactor_ThrowsInvalidOperationException()
    {
        var item = new CargoItem
        {
            DangerousGood = new DangerousGood
            {
                UnNumber = "9998",
                Name = "TESTSTOFF",
                TransportCategory = 2,
                CalculationFactor = null,
                AdrVersion = "2025"
            },
            PackageCount = 1,
            QuantityPerPackage = 10
        };

        var exception = Assert.Throws<InvalidOperationException>(
            () => _service.CalculatePoints(item));

        Assert.Contains(
            "kein gültiger Multiplikator",
            exception.Message);
    }

    [Fact]
    public void CalculatePoints_WithDecimalQuantity_ReturnsCorrectValue()
    {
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
            PackageCount = 2,
            QuantityPerPackage = 12.5m
        };

        var result = _service.CalculatePoints(item);

        Assert.Equal(75m, result);
    }

    [Fact]
    public void CreateCargoText_ContainsMultipleDangerousGoods()
    {
        var viewModel = CreateViewModel();
        var calculationService = new AdrCalculationService();

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
                new CargoItem
                {
                    DangerousGood = new DangerousGood
                    {
                        UnNumber = "1978",
                        Name = "PROPAN",
                        TransportCategory = 2,
                        CalculationFactor = 3,
                        AdrVersion = "2025"
                    },
                    PackageCount = 1,
                    QuantityPerPackage = 10
                },
                calculationService));

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
                new CargoItem
                {
                    DangerousGood = new DangerousGood
                    {
                        UnNumber = "1090",
                        Name = "ACETON",
                        TransportCategory = 3,
                        CalculationFactor = 1,
                        AdrVersion = "2025"
                    },
                    PackageCount = 1,
                    QuantityPerPackage = 20
                },
                calculationService));

        var text = viewModel.CreateCargoText();

        Assert.Contains(
            "UN 1978 - PROPAN (Kategorie 2): 10 kg/l (30 Punkte)",
            text);

        Assert.Contains(
            "UN 1090 - ACETON (Kategorie 3): 20 kg/l (20 Punkte)",
            text);
    }

    [Theory]
    [InlineData("1000,001", "> 1000")]
    [InlineData("999,9999", "≤ 1000")]
    [InlineData("0,0000000000000000000000000001", "≤ 1000")]
    public void CargoText_PreservesPrecision(string input, string comparison)
    {
        var viewModel = CreateViewModel();
        var item = CreateCargoItem(3, 1, 1, decimal.Parse(input, System.Globalization.CultureInfo.GetCultureInfo("de-DE")));
        viewModel.CargoItems.Add(new CargoItemViewModel(item, _service));

        var text = viewModel.CreateCargoText();
        Assert.Contains($"{input} kg/l ({input} Punkte)", text);
        Assert.Contains($"Beförderungskategorie 3: {input} kg/l ({input} Punkte)", text);
        Assert.Contains($"Gesamtsumme: {input} Punkte ({comparison}).", text);
        Assert.Equal($"{input} / 1000 Punkte", viewModel.LimitStatus);
    }

    [Theory]
    [InlineData(1000, "≤ 1000")]
    [InlineData(1001, "> 1000")]
    public void CreateCargoText_ShowsCorrectLimitComparison(
    decimal points,
    string expectedText)
    {
        var viewModel = CreateViewModel();
        var calculationService = new AdrCalculationService();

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

        var text = viewModel.CreateCargoText();

        Assert.Contains(expectedText, text);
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

        var dangerousGoodsService = new DangerousGoodsService(context);
        var calculationService = new AdrCalculationService();
        var cargoTextService = new CargoTextService();

        return new MainWindowViewModel(
            dangerousGoodsService,
            calculationService,
            cargoTextService);
    }
}
