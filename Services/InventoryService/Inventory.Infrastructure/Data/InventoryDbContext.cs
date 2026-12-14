using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Entities;
using Shared.Messaging.Entities;

namespace Inventory.Infrastructure.Data;
public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(i => i.Id);

            entity.HasIndex(i => i.ProductId).IsUnique();

            entity.ToTable(table =>
                table.HasCheckConstraint(
                "CK_InventoryItems_Quantity_NonNegative",
                "\"Quantity\" >= 0"));
        });

        modelBuilder.Entity<InboxMessage>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Type)
                .IsRequired();

            entity.Property(m => m.Payload)
                .IsRequired();

            entity.Property(m => m.ReceivedAt)
                .IsRequired();

            entity.Property(m => m.AttemptCount)
                .HasDefaultValue(0);

            entity.Property(m => m.LastError)
                .HasMaxLength(2000);

            // Index for retrieving pending messages in creation order.
            entity.HasIndex(m => new { m.ReceivedAt, m.Id })
                .HasDatabaseName("IX_InboxMessages_Pending_ReceivedAt")
                .HasFilter(
                    "\"ProcessedAt\" IS NULL AND \"DeadLetteredAt\" IS NULL"); 

            // Index for finding messages eligible for retry.
            entity.HasIndex(m => m.NextAttemptAt)
                .HasDatabaseName("IX_InboxMessages_Pending_NextAttemptAt")
                .HasFilter(
                    "\"ProcessedAt\" IS NULL AND \"DeadLetteredAt\" IS NULL");
        });
    }
}