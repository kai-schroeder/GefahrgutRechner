using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using GefahrgutRechner.ViewModels;

namespace Tests;

public class CargoItemViewModelTests
{
    private readonly AdrCalculationService _calculationService = new();

    [Theory]
    [InlineData(1, "erstickend", "5A")]
    [InlineData(4, "entzündbar", "5F")]
    [InlineData(12, "giftig, oxidierend, ätzend", "5TOC")]
    public void CargoItem_PreservesSelectedVariant(int number, string specification, string code)
    {
        var item = new CargoItem
        {
            DangerousGood = new DangerousGood
            {
                UnNumber = "1950",
                Name = "DRUCKGASPACKUNGEN",
                SequenceNumber = number,
                Specification = specification,
                ClassificationCode = code
            }
        };

        var viewModel = new CargoItemViewModel(item, _calculationService);

        Assert.Equal(number, viewModel.SequenceNumber);
        Assert.Equal(specification, viewModel.Specification);
        Assert.Equal(code, viewModel.ClassificationCode);
    }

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
