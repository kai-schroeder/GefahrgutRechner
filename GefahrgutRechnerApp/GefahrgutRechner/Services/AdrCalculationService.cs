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

        if (item.DangerousGood.TransportCategory == 0)
        {
            throw new InvalidOperationException(
                "Gefahrgüter der Beförderungskategorie 0 können nicht über die 1000-Punkte-Regel freigestellt werden.");
        }

        if (item.DangerousGood.CalculationFactor is null)
        {
            throw new InvalidOperationException(
                "Für dieses Gefahrgut ist kein gültiger Multiplikator hinterlegt.");
        }

        return CalculateTotalQuantity(item.PackageCount, item.QuantityPerPackage) * item.DangerousGood.CalculationFactor.Value;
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