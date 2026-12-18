using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using GefahrgutRechner.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit.Sdk;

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
        var cargoTextService = new CargoTextService();

        var viewModel =
            new MainWindowViewModel(service, calculationService, cargoTextService);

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
        var cargoTextService = new CargoTextService();

        var viewModel =
            new MainWindowViewModel(service, calculationService, cargoTextService);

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
        var cargoTextService = new CargoTextService();

        var viewModel =
            new MainWindowViewModel(service, calculationService, cargoTextService);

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
        var cargoTextService = new CargoTextService();

        var viewModel =
            new MainWindowViewModel(service, calculationService, cargoTextService);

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
        var cargoTextService = new CargoTextService();

        var viewModel =
            new MainWindowViewModel(service, calculationService, cargoTextService);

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
    public void LimitStatus_WhenLimitExceeded_ShowsWarning()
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
                    QuantityPerPackage = 1001
                },
                calculationService));

        Assert.False(viewModel.IsWithinLimit);

        Assert.Equal(
            "1001 / 1000 Punkte",
            viewModel.LimitStatus);

        Assert.Contains(
            "Freistellungsgrenze",
            viewModel.LimitWarning);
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

        var dangerousGoodsService = new DangerousGoodsService(context);

        var calculationService = new AdrCalculationService();
        var cargoTextService = new CargoTextService();

        var viewModel =
            new MainWindowViewModel(dangerousGoodsService, calculationService, cargoTextService);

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

        var dangerousGoodsService = new DangerousGoodsService(context);
        var calculationService = new AdrCalculationService();
        var cargoTextService = new CargoTextService();

        var viewModel =
            new MainWindowViewModel(
                dangerousGoodsService,
                calculationService,
                cargoTextService);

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

    public static MainWindowViewModel CreateViewModel(Action<string>? copyToClipboard = null)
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
            cargoTextService,
            copyToClipboard);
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

    [Theory]
    [InlineData("", "12")]
    [InlineData("abc", "12")]
    [InlineData("1,5", "12")]
    [InlineData("2147483648", "12")]
    [InlineData("1", "")]
    [InlineData("1", "abc")]
    [InlineData("1", "1.5")]
    [InlineData("1", "1.000,25")]
    [InlineData("1", "1,")]
    [InlineData("1", "1,2,3")]
    [InlineData("1", "79228162514264337593543950336")]
    public void InvalidInput_BlocksAddAndEditWithoutReusingPreviousValues(
        string count, string quantity)
    {
        var viewModel = CreateViewModel();
        viewModel.SelectedDangerousGood = CreateDangerousGood();
        viewModel.QuantityPerPackage = 12;
        viewModel.AddCargoItemCommand.Execute(null);
        var original = Assert.Single(viewModel.CargoItems);
        viewModel.SelectedCargoItem = original;
        Assert.True(viewModel.AddCargoItemCommand.CanExecute(null));
        Assert.True(viewModel.EditCargoItemCommand.CanExecute(null));

        viewModel.PackageCountText = count;
        viewModel.QuantityPerPackageText = quantity;

        Assert.True(viewModel.HasErrors);
        Assert.NotNull(viewModel.ErrorMessage);
        Assert.False(viewModel.AddCargoItemCommand.CanExecute(null));
        Assert.False(viewModel.EditCargoItemCommand.CanExecute(null));

        // Auch ein direkter Aufruf ohne CanExecute darf die Ladung nicht ändern.
        viewModel.AddCargoItemCommand.Execute(null);
        viewModel.EditCargoItemCommand.Execute(null);
        Assert.Same(original, Assert.Single(viewModel.CargoItems));
        Assert.Equal(36m, viewModel.TotalPoints);
    }

    [Fact]
    public void CorrectedInput_EnablesCommandsOnlyWhenBothFieldsAreValid()
    {
        var viewModel = CreateViewModel();
        viewModel.SelectedDangerousGood = CreateDangerousGood();
        viewModel.QuantityPerPackage = 12;
        viewModel.AddCargoItemCommand.Execute(null);
        viewModel.SelectedCargoItem = Assert.Single(viewModel.CargoItems);

        viewModel.PackageCountText = "x";
        viewModel.QuantityPerPackageText = "1.5";
        Assert.NotEmpty(viewModel.GetErrors(nameof(viewModel.PackageCountText)));
        Assert.NotEmpty(viewModel.GetErrors(nameof(viewModel.QuantityPerPackageText)));

        viewModel.PackageCountText = "2";
        Assert.Empty(viewModel.GetErrors(nameof(viewModel.PackageCountText)));
        Assert.True(viewModel.HasErrors);
        Assert.False(viewModel.AddCargoItemCommand.CanExecute(null));
        Assert.False(viewModel.EditCargoItemCommand.CanExecute(null));

        viewModel.QuantityPerPackageText = "1,5";
        Assert.False(viewModel.HasErrors);
        Assert.Null(viewModel.ErrorMessage);
        Assert.True(viewModel.AddCargoItemCommand.CanExecute(null));
        Assert.True(viewModel.EditCargoItemCommand.CanExecute(null));
        viewModel.EditCargoItemCommand.Execute(null);
        Assert.Equal(3m, Assert.Single(viewModel.CargoItems).TotalQuantity);

        viewModel.AddCargoItemCommand.Execute(null);
        Assert.Equal(18m, viewModel.TotalPoints);
        Assert.False(viewModel.HasErrors);
        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.AddCargoItemCommand.CanExecute(null));
        Assert.False(viewModel.EditCargoItemCommand.CanExecute(null));
    }

    [Fact]
    public async Task EditCargoItem_UpdatesSelectedItemAndTotals()
    {
        var viewModel = CreateViewModel();

        var calculationService = new AdrCalculationService();

        var cargoItem = new CargoItem
        {
            DangerousGood = CreateDangerousGood(),
            PackageCount = 2,
            QuantityPerPackage = 50
        };

        var cargoItemViewModel =
            new CargoItemViewModel(
                cargoItem,
                calculationService);

        viewModel.CargoItems.Add(cargoItemViewModel);

        viewModel.SelectedCargoItem = cargoItemViewModel;

        viewModel.PackageCount = 4;
        viewModel.QuantityPerPackage = 25;

        viewModel.EditCargoItemCommand.Execute(null);

        Assert.Single(viewModel.CargoItems);

        var editedItem = viewModel.CargoItems[0];

        Assert.Equal(4, editedItem.PackageCount);
        Assert.Equal(25m, editedItem.QuantityPerPackage);
        Assert.Equal(100m, editedItem.TotalQuantity);
        Assert.Equal(300m, editedItem.Points);

        Assert.Equal(300m, viewModel.TotalPoints);

        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task EditCargoItem_WithoutSelection_SetsErrorMessage()
    {
        var viewModel = CreateViewModel();

        viewModel.PackageCount = 2;
        viewModel.QuantityPerPackage = 50;

        viewModel.EditCargoItemCommand.Execute(null);

        Assert.Empty(viewModel.CargoItems);

        Assert.Equal(
            "Bitte zuerst eine Ladungsposition auswählen.",
            viewModel.ErrorMessage);
    }

    [Fact]
    public async Task EditCargoItem_WithInvalidQuantity_DoesNotChangeItem()
    {
        var viewModel = CreateViewModel();

        var calculationService = new AdrCalculationService();

        var cargoItem = new CargoItem
        {
            DangerousGood = CreateDangerousGood(),
            PackageCount = 2,
            QuantityPerPackage = 50
        };

        var cargoItemViewModel =
            new CargoItemViewModel(
                cargoItem,
                calculationService);

        viewModel.CargoItems.Add(cargoItemViewModel);
        viewModel.SelectedCargoItem = cargoItemViewModel;

        viewModel.QuantityPerPackage = 0;

        viewModel.EditCargoItemCommand.Execute(null);

        Assert.Equal(2, viewModel.CargoItems[0].PackageCount);
        Assert.Equal(50m, viewModel.CargoItems[0].QuantityPerPackage);

        Assert.Equal(
            "Die Menge je Verpackung muss größer als 0 sein.",
            viewModel.ErrorMessage);
    }

    [Fact]
    public void ConfirmCargoItem_AddsThenEditsSelectedRowAndAddsNewSearchResult()
    {
        var viewModel = CreateViewModel();
        viewModel.SelectedDangerousGood = CreateDangerousGood();
        Assert.False(viewModel.ConfirmCargoItemCommand.CanExecute(null));

        viewModel.QuantityPerPackageText = "1,5";
        Assert.True(viewModel.ConfirmCargoItemCommand.CanExecute(null));
        viewModel.ConfirmCargoItemCommand.Execute(null);
        var original = Assert.Single(viewModel.CargoItems);
        Assert.Equal(1.5m, original.TotalQuantity);
        Assert.False(viewModel.ConfirmCargoItemCommand.CanExecute(null));

        viewModel.SelectedCargoItem = original;
        viewModel.QuantityPerPackageText = "1.5";
        Assert.False(viewModel.ConfirmCargoItemCommand.CanExecute(null));
        viewModel.QuantityPerPackageText = "2,5";
        Assert.True(viewModel.ConfirmCargoItemCommand.CanExecute(null));
        viewModel.ConfirmCargoItemCommand.Execute(null);
        var edited = Assert.Single(viewModel.CargoItems);
        Assert.Equal(2.5m, edited.TotalQuantity);

        var nextGood = CreateDangerousGood();
        viewModel.SelectedDangerousGood = nextGood;
        Assert.Null(viewModel.SelectedCargoItem);
        viewModel.QuantityPerPackageText = "4";
        viewModel.ConfirmCargoItemCommand.Execute(null);
        Assert.Equal(2, viewModel.CargoItems.Count);
        Assert.Same(edited, viewModel.CargoItems[0]);
        Assert.Same(nextGood, viewModel.CargoItems[1].CargoItem.DangerousGood);
    }

    [Theory]
    [InlineData("9999")]
    [InlineData("Unbekannt")]
    public void Search_NoMatch_ShowsMessageUntilInputChanges(string term)
    {
        var viewModel = CreateViewModel();
        viewModel.SearchText = term;
        Assert.Null(viewModel.SearchMessage);

        viewModel.SearchCommand.Execute(null);

        Assert.Empty(viewModel.SearchResults);
        Assert.Equal($"Kein Gefahrgut für „{term}“ gefunden.", viewModel.SearchMessage);
        viewModel.SearchText = "1090";
        Assert.Null(viewModel.SearchMessage);
    }

    [Fact]
    public void SearchCommand_WithoutSearchText_CannotExecute()
    {
        var viewModel = CreateViewModel();

        viewModel.SearchText = string.Empty;

        Assert.False(
            viewModel.SearchCommand.CanExecute(null));
    }

    [Fact]
    public void SearchCommand_WithSearchText_CanExecute()
    {
        var viewModel = CreateViewModel();

        viewModel.SearchText = "1090";

        Assert.True(
            viewModel.SearchCommand.CanExecute(null));
    }

    [Fact]
    public void AddCargoItemCommand_WithoutSelectedDangerousGood_CannotExecute()
    {
        var viewModel = CreateViewModel();

        Assert.False(
            viewModel.AddCargoItemCommand.CanExecute(null));
    }

    [Fact]
    public void AddCargoItemCommand_WithSelectedDangerousGoodAndValidInput_CanExecute()
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedDangerousGood =
            CreateDangerousGood();

        viewModel.PackageCount = 1;
        viewModel.QuantityPerPackage = 10;

        Assert.True(
            viewModel.AddCargoItemCommand.CanExecute(null));
    }

    [Fact]
    public void CargoItemCommands_WithoutSelection_CannotExecute()
    {
        var viewModel = CreateViewModel();

        Assert.False(
            viewModel.EditCargoItemCommand.CanExecute(null));

        Assert.False(
            viewModel.RemoveCargoItemCommand.CanExecute(null));
    }

    [Fact]
    public void CargoItemCommands_WithSelection_CanExecute()
    {
        var viewModel = CreateViewModel();

        var calculationService =
            new AdrCalculationService();

        var cargoItem = new CargoItem
        {
            DangerousGood = CreateDangerousGood(),
            PackageCount = 1,
            QuantityPerPackage = 10
        };

        var cargoItemViewModel =
            new CargoItemViewModel(
                cargoItem,
                calculationService);

        viewModel.CargoItems.Add(cargoItemViewModel);
        viewModel.SelectedCargoItem = cargoItemViewModel;

        Assert.True(
            viewModel.EditCargoItemCommand.CanExecute(null));

        Assert.True(
            viewModel.RemoveCargoItemCommand.CanExecute(null));
    }

    [Fact]
    public void AddCargoItemCommand_WithValidInput_CanExecute()
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedDangerousGood =
            CreateDangerousGood();

        viewModel.PackageCount = 2;
        viewModel.QuantityPerPackage = 25;

        Assert.True(
            viewModel.AddCargoItemCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(-1, 25)]
    [InlineData(1, 0)]
    [InlineData(1, -10)]
    public void AddCargoItemCommand_WithInvalidInput_CannotExecute(
    int packageCount,
    decimal quantity)
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedDangerousGood =
            CreateDangerousGood();

        viewModel.PackageCount = packageCount;
        viewModel.QuantityPerPackage = quantity;

        Assert.False(
            viewModel.AddCargoItemCommand.CanExecute(null));
    }

    [Fact]
    public void CreateCargoText_GroupsSameDangerousGoodAndSumsQuantityAndPoints()
    {
        var viewModel = CreateViewModel();
        var calculationService = new AdrCalculationService();

        var dangerousGood = new DangerousGood
        {
            UnNumber = "1978",
            Name = "PROPAN",
            TransportCategory = 2,
            CalculationFactor = 3,
            AdrVersion = "2025"
        };

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
                new CargoItem
                {
                    DangerousGood = dangerousGood,
                    PackageCount = 1,
                    QuantityPerPackage = 33
                },
                calculationService));

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
                new CargoItem
                {
                    DangerousGood = dangerousGood,
                    PackageCount = 1,
                    QuantityPerPackage = 11
                },
                calculationService));

        var text = viewModel.CreateCargoText();

        Assert.StartsWith("Beförderung gemäß Unterabschnitt 1.1.3.6 ADR.", text);

        Assert.Contains(
            "UN 1978 - PROPAN (Kategorie 2): 44 kg/l (132 Punkte)",
            text);
    }

    [Fact]
    public void CopyCargoText_ConfirmsSuccessfulCopyUntilCargoChanges()
    {
        string? copied = null;
        var viewModel = CreateViewModel(text => copied = text);
        viewModel.SelectedDangerousGood = CreateDangerousGood();
        viewModel.QuantityPerPackage = 10;
        viewModel.AddCargoItemCommand.Execute(null);
        Assert.Null(viewModel.CopyMessage);

        viewModel.CopyCargoTextCommand.Execute(null);

        Assert.Equal(viewModel.CreateCargoText(), copied);
        Assert.Equal("Ladungstext in die Zwischenablage kopiert.", viewModel.CopyMessage);
        viewModel.SelectedCargoItem = Assert.Single(viewModel.CargoItems);
        viewModel.RemoveCargoItemCommand.Execute(null);
        Assert.Null(viewModel.CopyMessage);
    }

    [Fact]
    public void CopyCargoText_WhenClipboardBusy_ReportsFailureAndAllowsRetry()
    {
        var viewModel = CreateViewModel(_ => throw new System.Runtime.InteropServices.COMException());
        viewModel.SelectedDangerousGood = CreateDangerousGood();
        viewModel.QuantityPerPackage = 10;
        viewModel.AddCargoItemCommand.Execute(null);

        viewModel.CopyCargoTextCommand.Execute(null);

        Assert.Contains("fehlgeschlagen", viewModel.CopyMessage);
        Assert.True(viewModel.CopyCargoTextCommand.CanExecute(null));
    }

    [Fact]
    public void CopyCargoText_BlocksAboveLimitAndAllowsCopyAgainAfterCorrection()
    {
        string? copied = null;
        var viewModel = CreateViewModel(text => copied = text);
        var copy = viewModel.CopyCargoTextCommand;
        viewModel.SelectedDangerousGood = new DangerousGood
        {
            UnNumber = "1202",
            Name = "DIESELKRAFTSTOFF",
            TransportCategory = 3,
            CalculationFactor = 1,
            AdrVersion = "2025"
        };
        viewModel.QuantityPerPackage = 1000;
        viewModel.AddCargoItemCommand.Execute(null);
        Assert.True(copy.CanExecute(null));
        copy.Execute(null);
        Assert.Equal(viewModel.CreateCargoText(), copied);

        var previousText = copied;
        viewModel.QuantityPerPackage = 0.001m;
        viewModel.AddCargoItemCommand.Execute(null);
        Assert.False(copy.CanExecute(null));
        copy.Execute(null);
        Assert.Equal(previousText, copied);
        Assert.Null(viewModel.CopyMessage);

        viewModel.SelectedCargoItem = viewModel.CargoItems[0];
        viewModel.QuantityPerPackage = 999;
        viewModel.EditCargoItemCommand.Execute(null);
        Assert.True(copy.CanExecute(null));

        viewModel.QuantityPerPackage = 1000;
        viewModel.EditCargoItemCommand.Execute(null);
        Assert.False(copy.CanExecute(null));
        viewModel.SelectedCargoItem = viewModel.CargoItems[1];
        viewModel.RemoveCargoItemCommand.Execute(null);
        Assert.True(copy.CanExecute(null));
    }

    [Fact]
    public void CopyCargoTextCommand_WithoutCargoItems_CannotExecute()
    {
        var viewModel = CreateViewModel(); ;

        Assert.False(
            viewModel.CopyCargoTextCommand.CanExecute(null));
    }

    [Fact]
    public void CopyCargoTextCommand_WithCargoItems_CanExecute()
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
                    QuantityPerPackage = 11
                },
                calculationService));

        viewModel.CopyCargoTextCommand.RaiseCanExecuteChanged();

        Assert.True(
            viewModel.CopyCargoTextCommand.CanExecute(null));
    }

    [Fact]
    public void CreateCargoText_ReturnsExpectedCompactFormat()
    {
        var viewModel = CreateViewModel();
        var calculationService = new AdrCalculationService();
        

        var dangerousGood = new DangerousGood
        {
            UnNumber = "1978",
            Name = "PROPAN",
            TransportCategory = 2,
            CalculationFactor = 3,
            AdrVersion = "2025"
        };

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
                new CargoItem
                {
                    DangerousGood = dangerousGood,
                    PackageCount = 1,
                    QuantityPerPackage = 33
                },
                calculationService));

        viewModel.CargoItems.Add(
            new CargoItemViewModel(
                new CargoItem
                {
                    DangerousGood = dangerousGood,
                    PackageCount = 1,
                    QuantityPerPackage = 11
                },
                calculationService));

        var text = viewModel.CreateCargoText();

        var expected = string.Join(Environment.NewLine,
            "Beförderung gemäß Unterabschnitt 1.1.3.6 ADR.",
            "",
            "UN 1978 - PROPAN (Kategorie 2): 44 kg/l (132 Punkte)",
            "",
            "Gesamtsumme: 132 Punkte (≤ 1000).",
            "");

        Assert.Equal(expected, text);
    }
}
