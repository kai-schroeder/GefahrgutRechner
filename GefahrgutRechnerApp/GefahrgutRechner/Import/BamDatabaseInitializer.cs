using GefahrgutRechner.Data;
using Microsoft.EntityFrameworkCore;

namespace GefahrgutRechner.Import;

public class BamDatabaseInitializer
{
    private readonly AdrDbContext _dbContext;
    private readonly BamDataImporter _importer;

    public BamDatabaseInitializer(
        AdrDbContext dbContext,
        BamDataImporter importer)
    {
        _dbContext = dbContext;
        _importer = importer;
    }

    public async Task InitializeAsync(string bamFilePath)
    {
        await _dbContext.Database.MigrateAsync();

        if (await _dbContext.DangerousGoods.AnyAsync())
        {
            return;
        }

        await _importer.ImportAsync(bamFilePath);
    }
}