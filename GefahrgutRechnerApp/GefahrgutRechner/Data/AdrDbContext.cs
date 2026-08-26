using GefahrgutRechner.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace GefahrgutRechner.Data
{
    public class AdrDbContext : DbContext
    {
        public AdrDbContext(DbContextOptions<AdrDbContext> options) : base(options)
        {
        }

        public DbSet<DangerousGood> DangerousGoods =>
            Set<DangerousGood>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AdrDbContext).Assembly);
        }
    }
}
