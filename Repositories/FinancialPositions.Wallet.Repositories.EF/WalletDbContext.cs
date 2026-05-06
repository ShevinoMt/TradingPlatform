using FinancialPositions.Wallet.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialPositions.Wallet.Repositories.EF
{
    public class WalletDbContext : DbContext
    {
        public WalletDbContext(DbContextOptions<WalletDbContext> options) : base(options)
        {
        }

        public DbSet<Core.Entities.Wallet> Wallets { get; set; } = null!;
        public DbSet<WalletTransaction> Transactions { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Core.Entities.Wallet>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.Property(e => e.Currency).HasMaxLength(8).IsRequired();
                entity.Property(e => e.AvailableBalance).HasPrecision(18, 8);
                entity.Property(e => e.LockedBalance).HasPrecision(18, 8);
                entity.Ignore(e => e.TotalBalance);
            });

            modelBuilder.Entity<WalletTransaction>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.WalletId);
                entity.HasIndex(e => new { e.OrderId, e.Type });
                entity.Property(e => e.Amount).HasPrecision(18, 8);
                entity.Property(e => e.Type).HasConversion<string>();
                entity.Property(e => e.Note).HasMaxLength(256);
            });
        }
    }
}
