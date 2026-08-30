using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using Microsoft.EntityFrameworkCore;

namespace GefahrgutRechner.Services;

public class DangerousGoodsService
{
    private readonly AdrDbContext _dbContext;

    public DangerousGoodsService(AdrDbContext dbContext)
    {
        _dbContext = dbContext;

    }

    public async Task<List<DangerousGood>> SearchByUnNumberAsync(
        string unNumber)
    {
        if (string.IsNullOrWhiteSpace(unNumber))
        {
            return [];
        }

        var normalized = unNumber
            .Trim()
            .Replace("UN", "", StringComparison.OrdinalIgnoreCase)
            .Trim();

        return await _dbContext.DangerousGoods
            .AsNoTracking()
            .Where(x => x.UnNumber == normalized)
            .OrderBy(x => x.SequenceNumber)
            .ToListAsync();
    }

    public async Task<List<DangerousGood>> SearchByNameAsync(
        string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return [];
        }

        var term = searchTerm.Trim();

        return await _dbContext.DangerousGoods
            .AsNoTracking()
            .Where(x =>
                x.Name != null &&
                EF.Functions.Like(x.Name, $"%{term}%"))
            .OrderBy(x => x.Name)
            .ThenBy(x => x.UnNumber)
            .ThenBy(x => x.SequenceNumber)
            .ToListAsync();

    }

}