using Microsoft.EntityFrameworkCore;
using ProjektZespolowy.SplitPayment.Models;

namespace ProjektZespolowy.SplitPayment.Data;

public class SplitPaymentDbContext : DbContext
{
    public SplitPaymentDbContext(DbContextOptions<SplitPaymentDbContext> options)
        : base(options)
    {
    }

    public DbSet<SplitPaymentRequest> SplitPaymentRequests { get; set; }
    public DbSet<UserPayment> UserPayments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // SplitPaymentRequest configuration
        modelBuilder.Entity<SplitPaymentRequest>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.TotalAmount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(e => e.Currency)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(e => e.Description)
                .HasMaxLength(500);

            entity.Property(e => e.ItemsJson)
                .HasColumnType("TEXT")
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .IsRequired();

            entity.Property(e => e.Status)
                .IsRequired();

            entity.Property(e => e.SplitType)
                .IsRequired();

            // Relationship
            entity.HasMany(e => e.UserPayments)
                .WithOne(u => u.SplitPaymentRequest)
                .HasForeignKey(u => u.SplitPaymentRequestId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // UserPayment configuration
        modelBuilder.Entity<UserPayment>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.UserId)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.UserName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.UserEmail)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(e => e.Percentage)
                .HasColumnType("decimal(5,2)");

            entity.Property(e => e.Status)
                .IsRequired();

            // Indexes
            entity.HasIndex(e => e.SplitPaymentRequestId);
            entity.HasIndex(e => e.UserId);
        });
    }
}
