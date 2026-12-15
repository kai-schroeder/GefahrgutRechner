using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;
using System.Net;
using System.Text;

namespace Tests;

public class BamUpdateTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory();
    private readonly AdrDbContext _db;
    private readonly TestClock _clock = new();
    private readonly BamDatabaseInitializer _initializer;
    private readonly byte[] _csv;
    private string LocalFile => Path.Combine(_folder.FullName, "ADR25_csv.txt");

    public BamUpdateTests()
    {
        _csv = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataImport", "ADR25_csv.txt"));
        File.WriteAllBytes(LocalFile, _csv);
        _db = new AdrDbContext(new DbContextOptionsBuilder<AdrDbContext>()
            .UseSqlite("Data Source=:memory:").Options);
        _db.Database.OpenConnection();
        _initializer = CreateInitializer();
    }

    private BamDatabaseInitializer CreateInitializer() => new(_db, new BamDataImporter(_db), _clock);

    private byte[] ChangedCsv() => Encoding.Latin1.GetBytes(
        Encoding.Latin1.GetString(_csv).Replace("\tACETON\t", "\tTESTNAME\t"));

    [Fact]
    public async Task Startup_RefreshesChangedFile_RepairsPartialImport_AndSkipsUnchangedData()
    {
        await _initializer.InitializeAsync(_folder.FullName);
        var original = _initializer.Current;
        Assert.Equal(3374, original.RecordCount);
        Assert.Equal(2025, original.AdrYear);

        await _initializer.InitializeAsync(_folder.FullName);
        Assert.Equal(original.ImportedAtUtc, _initializer.Current.ImportedAtUtc);

        File.WriteAllBytes(LocalFile, ChangedCsv());
        await _initializer.InitializeAsync(_folder.FullName);
        Assert.NotEqual(original.CsvSha256, _initializer.Current.CsvSha256);
        Assert.Equal("TESTNAME", (await _db.DangerousGoods.SingleAsync(x => x.UnNumber == "1090")).Name);

        await _db.DangerousGoods.Where(x => x.UnNumber == "1090").ExecuteDeleteAsync();
        await _initializer.InitializeAsync(_folder.FullName);
        Assert.Equal(3374, await _db.DangerousGoods.CountAsync());
        Assert.Single(await _db.BamImports.ToListAsync());

        File.WriteAllText(LocalFile, "ungültige Datei");
        var warning = await _initializer.InitializeAsync(_folder.FullName);
        Assert.NotNull(warning);
        Assert.Equal("TESTNAME", (await _db.DangerousGoods.SingleAsync(x => x.UnNumber == "1090")).Name);
    }

    [Fact]
    public async Task Download_ComparesCsvAndKeepsOnlineUpdateAfterRestart()
    {
        await _initializer.InitializeAsync(_folder.FullName);
        var same = await DownloadAsync("ADR25_csv.txt", _csv);
        Assert.Equal(_initializer.Current.CsvSha256, same.CsvSha256);
        Assert.NotNull(_initializer.GetUpdateBlockReason(same));

        var changed = await DownloadAsync("ADR25_csv.txt", ChangedCsv());
        Assert.Null(_initializer.GetUpdateBlockReason(changed));
        await _initializer.InstallAsync(changed);
        var restarted = CreateInitializer();
        await restarted.InitializeAsync(_folder.FullName);
        Assert.True(restarted.Current.FromDownload);
        Assert.Equal(changed.CsvSha256, restarted.Current.CsvSha256);
        Assert.Equal(3374, await _db.DangerousGoods.CountAsync());
    }

    [Fact]
    public async Task NewEdition_BlockedUntilJanuaryAndNeverDowngraded()
    {
        await _initializer.InitializeAsync(_folder.FullName);
        var next = await DownloadAsync("ADR27_csv.txt", _csv);
        Assert.Contains("01.01.2027", _initializer.GetUpdateBlockReason(next));
        await Assert.ThrowsAsync<InvalidDataException>(() => _initializer.InstallAsync(next));
        Assert.Equal(2025, _initializer.Current.AdrYear);

        _clock.Year = 2027;
        Assert.Null(_initializer.GetUpdateBlockReason(next));
        await _initializer.InstallAsync(next);
        await _initializer.InitializeAsync(_folder.FullName);
        Assert.Equal(2027, _initializer.Current.AdrYear);
        Assert.All(await _db.DangerousGoods.ToListAsync(), x => Assert.Equal("2027", x.AdrVersion));
        var old = await DownloadAsync("ADR25_csv.txt", _csv);
        await Assert.ThrowsAsync<InvalidDataException>(() => _initializer.InstallAsync(old));
    }

    [Fact]
    public async Task FailedInsert_RollsBackGoodsAndMetadata_AndAllowsRetry()
    {
        await _initializer.InitializeAsync(_folder.FullName);
        var original = _initializer.Current;
        var changed = await DownloadAsync("ADR25_csv.txt", ChangedCsv());
        await _db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectImport BEFORE INSERT ON DangerousGoods
            BEGIN SELECT RAISE(ABORT, 'Import error'); END;
            """);

        await Assert.ThrowsAsync<DbUpdateException>(() => _initializer.InstallAsync(changed));
        Assert.Equal(original.CsvSha256, (await _db.BamImports.SingleAsync()).CsvSha256);
        Assert.Equal(original.RecordCount, await _db.DangerousGoods.CountAsync());
        Assert.Equal("ACETON", (await _db.DangerousGoods.SingleAsync(x => x.UnNumber == "1090")).Name);

        await _db.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectImport");
        await _initializer.InstallAsync(changed);
        Assert.Equal(changed.CsvSha256, _initializer.Current.CsvSha256);
    }

    [Fact]
    public async Task InvalidArchiveOrTruncatedTable_LeavesDatabaseUntouched()
    {
        await _initializer.InitializeAsync(_folder.FullName);
        await Assert.ThrowsAsync<InvalidDataException>(() => DownloadAsync("other.txt", _csv));
        await Assert.ThrowsAsync<InvalidDataException>(() => DownloadAsync("ADR25_csv.txt", _csv, duplicate: true));
        var lines = Encoding.Latin1.GetString(_csv).Split('\n');
        var truncated = Encoding.Latin1.GetBytes(string.Join('\n', lines.Take(3)));
        var partial = await DownloadAsync("ADR25_csv.txt", truncated);
        await Assert.ThrowsAsync<InvalidDataException>(() => _initializer.InstallAsync(partial));
        Assert.Equal(3374, await _db.DangerousGoods.CountAsync());
    }

    private static async Task<BamDataset> DownloadAsync(string name, byte[] csv, bool duplicate = false)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using (var stream = zip.CreateEntry($"Tabellen/{name}").Open())
                stream.Write(csv);
            if (duplicate)
                zip.CreateEntry(name);
        }
        using var client = new HttpClient(new ArchiveHandler(buffer.ToArray()));
        return await new BamDownloadService(client).DownloadAsync();
    }

    private sealed class ArchiveHandler(byte[] archive) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal(BamDownloadService.DownloadUrl, request.RequestUri?.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(archive)
            });
        }
    }

    private sealed class TestClock : TimeProvider
    {
        public int Year { get; set; } = 2026;
        public override DateTimeOffset GetUtcNow() => new(Year, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    public void Dispose()
    {
        _db.Dispose();
        File.Delete(LocalFile);
        _folder.Delete();
    }
}
