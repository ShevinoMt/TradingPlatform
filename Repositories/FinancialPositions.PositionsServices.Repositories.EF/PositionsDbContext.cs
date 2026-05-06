using FinancialPositions.PositionsServices.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialPositions.PositionsServices.Repositories.EF
{
    public class PositionsDbContext : DbContext
    {
        public PositionsDbContext(DbContextOptions<PositionsDbContext> options)
            : base(options)
        {
        }

        public DbSet<Position> Positions { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Order> Orders { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Position>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.InstrumentId);
                entity.HasIndex(e => e.UserId);
                entity.Property(e => e.Quantity).HasPrecision(18, 8);
                entity.Property(e => e.InitialRate).HasPrecision(18, 8);
                entity.Property(e => e.Side).HasConversion<string>();
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Username).IsUnique();
                entity.Property(e => e.Username).HasMaxLength(64).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(256).IsRequired();
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.Status);
                entity.Property(e => e.InstrumentId).HasMaxLength(32).IsRequired();
                entity.Property(e => e.Quantity).HasPrecision(18, 8);
                entity.Property(e => e.RequestedPrice).HasPrecision(18, 8);
                entity.Property(e => e.LockedAmount).HasPrecision(18, 8);
                entity.Property(e => e.ExecutionPrice).HasPrecision(18, 8);
                entity.Property(e => e.ExecutedAmount).HasPrecision(18, 8);
                entity.Property(e => e.Side).HasConversion<string>();
                entity.Property(e => e.Status).HasConversion<string>();
                entity.Property(e => e.StatusReason).HasMaxLength(512);
            });
        }
    }
}
