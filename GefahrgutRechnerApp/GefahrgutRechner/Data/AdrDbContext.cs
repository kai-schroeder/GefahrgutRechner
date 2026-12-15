using GefahrgutRechner.Models;
using Microsoft.EntityFrameworkCore;

namespace GefahrgutRechner.Data
{
    public class AdrDbContext : DbContext
    {
        public AdrDbContext(DbContextOptions<AdrDbContext> options) : base(options)
        {
        }

        public DbSet<DangerousGood> DangerousGoods =>
            Set<DangerousGood>();

        public DbSet<BamImport> BamImports => Set<BamImport>();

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
                    .HasMaxLength(500);

                entity.Property(x => x.Specification)
                    .HasMaxLength(500);

                entity.Property(x => x.HazardClass)
                    .HasMaxLength(20);

                entity.Property(x => x.ClassificationCode)
                    .HasMaxLength(50);

                entity.Property(x => x.PackingGroup)
                    .HasMaxLength(10);

                entity.Property(x => x.AdrVersion)
                    .IsRequired()
                    .HasMaxLength(10);

                entity.HasIndex(x => x.UnNumber);
                entity.HasIndex(x => x.Name);
                entity.HasIndex(x => new
                {
                    x.UnNumber,
                    x.SequenceNumber
                });
            });
        }
    }
}
