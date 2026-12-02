using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;
using Shared.Messaging.Entities;

namespace OrderService.Infrastructure.Data;

public class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>(); 
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Status)
                .HasConversion<string>();
            entity.Property(o => o.TotalAmount)
                .HasPrecision(18, 2); 
            entity.HasMany(o => o.OrderItems)
                .WithOne()
                .HasForeignKey(i => i.OrderId);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.UnitPrice)
                .HasPrecision(18, 2);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Type)
                .IsRequired();

            entity.Property(m => m.Payload)
                .IsRequired();

            entity.Property(m => m.CreatedAt)
                .IsRequired();

            entity.Property(m => m.PublishedAt)
                .IsRequired(false);

            entity.Property(m => m.AttemptCount)
                .IsRequired()
                .HasDefaultValue(0);

            entity.Property(m => m.NextAttemptAt)
                .IsRequired(false);

            entity.Property(m => m.LastError)
                .IsRequired(false);

            entity.Property(m => m.DeadLetteredAt)
                .IsRequired(false);

            // Indexes for efficiently querying pending messages
            entity.HasIndex(m => m.PublishedAt);

            entity.HasIndex(m => m.NextAttemptAt);

            entity.HasIndex(m => m.DeadLetteredAt);
        });
    }
}