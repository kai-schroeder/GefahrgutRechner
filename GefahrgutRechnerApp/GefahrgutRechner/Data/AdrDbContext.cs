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
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<DangerousGood>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.UnNumber)
                    .IsRequired()
                    .HasMaxLength(4);

                entity.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.HasIndex(x => x.UnNumber);
                entity.HasIndex(x => x.Name);
            });
        }
    }
}
