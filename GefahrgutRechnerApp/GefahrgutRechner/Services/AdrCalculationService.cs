using GefahrgutRechner.Models;

namespace GefahrgutRechner.Services;

public class AdrCalculationService
{
    public decimal CalculateTotalQuantity(int packageCount, decimal quantityPerPackage)
    {
        if (packageCount <= 0)
            return 0;

        if (quantityPerPackage <= 0)
            return 0;

        return packageCount * quantityPerPackage;
    }

    public decimal CalculatePoints(CargoItem item)
    {
        var factor = item.DangerousGood.CalculationFactor ?? 0;

        return CalculateTotalQuantity(item.PackageCount, item.QuantityPerPackage) * factor;
    }

    public decimal CalculateTotalPoints(IEnumerable<CargoItem> items)
    {
        return items.Sum(CalculatePoints);
    }

    public IEnumerable<CategorySummary> CalculateCategorySummaries(IEnumerable<CargoItem> items)
    {
        return items
            .Where(x => x.DangerousGood.TransportCategory.HasValue)
            .GroupBy(x => x.DangerousGood.TransportCategory!.Value)
            .OrderBy(x => x.Key)
            .Select(x => new CategorySummary
            {
                TransportCategory = x.Key,
                Points = x.Sum(CalculatePoints)
            });
    }

    public bool IsWithinLimit(IEnumerable<CargoItem> items)
    {
        return CalculateTotalPoints(items) <= 1000;
    }
}