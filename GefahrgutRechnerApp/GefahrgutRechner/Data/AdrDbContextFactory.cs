using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System;
using System.Collections.Generic;
using System.Text;

namespace GefahrgutRechner.Data
{
    public class AdrDbContextFactory : IDesignTimeDbContextFactory<AdrDbContext>
    {
        public AdrDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AdrDbContext>();

            optionsBuilder.UseSqlite("Data Source=gefahrgut.db");

            return new AdrDbContext(optionsBuilder.Options);
        }
    }
}
