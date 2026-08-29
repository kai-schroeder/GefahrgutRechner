using System;
using System.Collections.Generic;
using System.Text;
using GefahrgutRechner;
using GefahrgutRechner.Data;
using GefahrgutRechner.Migrations;
using GefahrgutRechner.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace Tests
{
    public class AdrDbContextTests
    {
        [Fact]
        public async Task DangerousGood_CanBeSavedAndLoaded()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<AdrDbContext>()
                .UseSqlite(connection)
                .Options;

            using var context = new AdrDbContext(options);

            await context.Database.EnsureCreatedAsync();

            context.DangerousGoods.Add(new DangerousGood
            {
                UnNumber = "1090",
                SequenceNumber = 2,
                Name = "ACETON",
                Specification = "entzündbar",
                HazardClass = "3",
                ClassificationCode = "F1",
                PackingGroup = "II",
                TransportCategory = 2,
                //AdrLimit = 333,
                //QuantityUnit = "L",
                CalculationFactor = 3,
                AdrVersion = "2025"
            });

            await context.SaveChangesAsync();

            var dangerousGood = await context.DangerousGoods
                .SingleAsync();

            Assert.Equal("1090", dangerousGood.UnNumber);
            Assert.Equal("ACETON", dangerousGood.Name);
            Assert.Equal(3, dangerousGood.CalculationFactor);

            
        }


    }
}
