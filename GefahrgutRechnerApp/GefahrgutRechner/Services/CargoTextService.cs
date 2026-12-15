using GefahrgutRechner.Models;
using GefahrgutRechner.ViewModels;
using System.Text;

namespace GefahrgutRechner.Services;

public class CargoTextService
{
    public string CreateCargoText(
        IEnumerable<CargoItemViewModel> cargoItems,
        IEnumerable<CategorySummary> categorySummaries,
        decimal totalPoints,
        bool isWithinLimit)
    {
        var builder = new StringBuilder();

        builder.AppendLine(
            "Beförderungspapier-Angabe (nach ADR 5.4.1.1.1 f) Bem. 1)");
        builder.AppendLine();

        builder.AppendLine(
            "Beförderung gemäß Unterabschnitt 1.1.3.6 ADR.");
        builder.AppendLine();

        var groupedItems = cargoItems
            .GroupBy(x => new
            {
                x.UnNumber,
                x.Name,
                x.TransportCategory
            });

        foreach (var group in groupedItems)
        {
            var totalQuantity =
                group.Sum(x => x.TotalQuantity);

            var groupPoints =
                group.Sum(x => x.Points);

            builder.AppendLine(
                $"UN {group.Key.UnNumber} - {group.Key.Name} " +
                $"(Kategorie {group.Key.TransportCategory}): " +
                $"{NumberDisplay.Format(totalQuantity)} kg/l " +
                $"({NumberDisplay.Format(groupPoints)} Punkte)");
        }

        builder.AppendLine();

        foreach (var category in categorySummaries)
        {
            var totalQuantity = cargoItems
                .Where(x =>
                    x.TransportCategory ==
                    category.TransportCategory)
                .Sum(x => x.TotalQuantity);

            builder.AppendLine(
                $"Beförderungskategorie {category.TransportCategory}: " +
                $"{NumberDisplay.Format(totalQuantity)} kg/l " +
                $"({NumberDisplay.Format(category.Points)} Punkte)");
        }

        builder.AppendLine();

        var comparison =
            isWithinLimit ? "≤ 1000" : "> 1000";

        builder.AppendLine(
            $"Gesamtsumme: {NumberDisplay.Format(totalPoints)} Punkte ({comparison}).");

        return builder.ToString();
    }

}
