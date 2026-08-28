using System;
using System.Collections.Generic;
using System.Text;
using GefahrgutRechner.Data;
using GefahrgutRechner.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Tests
{
    public class DangerousGoodsTests
    {
        [Fact]
        public async Task DangerousGood_WithBamFields_CanBeSavedAndLoaded()
        {
            using var connection =
                new SqliteConnection("DataSource=:memory:");

            await connection.OpenAsync();

            var options =
                new DbContextOptionsBuilder<AdrDbContext>()
                    .UseSqlite(connection)
                    .Options;

            using var context = new AdrDbContext(options);

            await context.Database.EnsureCreatedAsync();

            var dangerousGood = new DangerousGood
            {
                UnNumber = "1263",
                SequenceNumber = 2,
                Name = "FARBE",
                Specification = "entzündbar",
                HazardClass = "3",
                ClassificationCode = "F1",
                PackingGroup = "II",
                TransportCategory = 2,
                CalculationFactor = 3,
                AdrVersion = "2025"
            };

            context.DangerousGoods.Add(dangerousGood);
            await context.SaveChangesAsync();

            var savedGood = await context.DangerousGoods
                .SingleAsync();

            Assert.Equal("1263", savedGood.UnNumber);
            Assert.Equal(2, savedGood.SequenceNumber);
            Assert.Equal("FARBE", savedGood.Name);
            Assert.Equal("entzündbar", savedGood.Specification);
            Assert.Equal("3", savedGood.HazardClass);
            Assert.Equal("F1", savedGood.ClassificationCode);
            Assert.Equal("II", savedGood.PackingGroup);
            Assert.Equal(2, savedGood.TransportCategory);
            Assert.Equal(3m, savedGood.CalculationFactor);
            Assert.Equal("2025", savedGood.AdrVersion);
        }

        [Fact]
        public async Task SameUnNumber_WithDifferentSequenceNumbers_IsAllowed()
        {
            using var connection =
                new SqliteConnection("DataSource=:memory:");

            await connection.OpenAsync();

            var options =
                new DbContextOptionsBuilder<AdrDbContext>()
                    .UseSqlite(connection)
                    .Options;

            using var context = new AdrDbContext(options);

            await context.Database.EnsureCreatedAsync();

            context.DangerousGoods.AddRange(
                new DangerousGood
                {
                    UnNumber = "1263",
                    SequenceNumber = 1,
                    Name = "FARBE",
                    PackingGroup = "I",
                    TransportCategory = 1,
                    CalculationFactor = 50,
                    AdrVersion = "2025"
                },
                new DangerousGood
                {
                    UnNumber = "1263",
                    SequenceNumber = 2,
                    Name = "FARBE",
                    PackingGroup = "II",
                    TransportCategory = 2,
                    CalculationFactor = 3,
                    AdrVersion = "2025"
                });

            await context.SaveChangesAsync();

            var count = await context.DangerousGoods
                .CountAsync(x => x.UnNumber == "1263");

            Assert.Equal(2, count);
        }
    }
}
