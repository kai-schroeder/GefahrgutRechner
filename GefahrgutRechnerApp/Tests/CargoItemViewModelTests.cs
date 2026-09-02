using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using GefahrgutRechner.ViewModels;

namespace Tests;

public class CargoItemViewModelTests
{
    private readonly AdrCalculationService _calculationService = new();

    [Fact]
    public void Properties_ReturnExpectedValues()
    {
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

        var viewModel = new CargoItemViewModel(
            cargoItem,
            _calculationService);

        Assert.Equal("1090", viewModel.UnNumber);
        Assert.Equal("ACETON", viewModel.Name);
        Assert.Equal(2, viewModel.TransportCategory);
        Assert.Equal(3m, viewModel.CalculationFactor);

        Assert.Equal(4, viewModel.PackageCount);
        Assert.Equal(25m, viewModel.QuantityPerPackage);

        Assert.Equal(100m, viewModel.TotalQuantity);
        Assert.Equal(300m, viewModel.Points);
    }
}