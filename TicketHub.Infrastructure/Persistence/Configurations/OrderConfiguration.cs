using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TicketHub.Domain.Entities;

namespace TicketHub.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Property(o => o.CustomerEmail).IsRequired().HasMaxLength(320);
        builder.Property(o => o.TotalAmount).HasColumnType("numeric(10,2)");
        builder.Property(o => o.RefundAmount).HasColumnType("numeric(10,2)");

        // Supports "WHERE CustomerEmail = x ORDER BY CreatedAt" without an in-memory sort.
        builder.HasIndex(o => new { o.CustomerEmail, o.CreatedAt });

        builder.HasMany(o => o.Lines)
            .WithOne()
            .HasForeignKey(l => l.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Lines is exposed as IReadOnlyList, so EF must populate the backing field rather than
        // going through the property.
        builder.Metadata
            .FindNavigation(nameof(Order.Lines))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
