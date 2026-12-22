using Cardie.Models;
using Microsoft.EntityFrameworkCore;

namespace Cardie.Data;

public class CardieDbContext(DbContextOptions<CardieDbContext> options) : DbContext(options)
{
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Card>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.CreditLimit).HasPrecision(18, 4);
            e.HasMany(c => c.Transactions)
             .WithOne(t => t.Card)
             .HasForeignKey(t => t.CardId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Transaction>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Amount).HasPrecision(18, 4);
            e.Property(t => t.Description).HasMaxLength(500);
        });
    }
}
