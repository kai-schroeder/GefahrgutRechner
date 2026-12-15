using GefahrgutRechner.Models;
using GefahrgutRechner.Services;

namespace GefahrgutRechner.ViewModels;

public class CargoItemViewModel
{
    private readonly AdrCalculationService _calculationService;

    public CargoItem CargoItem { get; }

    public CargoItemViewModel(
        CargoItem cargoItem,
        AdrCalculationService calculationService)
    {
        CargoItem = cargoItem;
        _calculationService = calculationService;
    }

    public string UnNumber => CargoItem.DangerousGood.UnNumber;

    public int SequenceNumber => CargoItem.DangerousGood.SequenceNumber;

    public string? Name => CargoItem.DangerousGood.Name;

    public string? Specification => CargoItem.DangerousGood.Specification;

    public string? ClassificationCode => CargoItem.DangerousGood.ClassificationCode;

    public int? TransportCategory => CargoItem.DangerousGood.TransportCategory;

    public decimal? CalculationFactor => CargoItem.DangerousGood.CalculationFactor;

    public int PackageCount => CargoItem.PackageCount;

    public decimal QuantityPerPackage => CargoItem.QuantityPerPackage;

    public decimal TotalQuantity =>
            _calculationService.CalculateTotalQuantity(
            PackageCount,
            QuantityPerPackage);

    public decimal Points => _calculationService.CalculatePoints(CargoItem);

    public string? HazardClass => CargoItem.DangerousGood.HazardClass;
}
