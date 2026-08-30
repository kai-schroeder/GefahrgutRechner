namespace GefahrgutRechner.Models;

public class CargoItem
{
    public DangerousGood DangerousGood { get; set; } = null!;

    public int PackageCount { get; set; }

    public decimal QuantityPerPackage { get; set; }

    public decimal TotalQuantity =>
        PackageCount * QuantityPerPackage;

    public decimal Points =>
        TotalQuantity *
        (DangerousGood.CalculationFactor ?? 0);
}