using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TicketHub.Domain.Entities;

namespace TicketHub.Infrastructure.Persistence.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Venue).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Category).IsRequired().HasMaxLength(100);
        builder.Property(e => e.TicketPrice).HasColumnType("numeric(10,2)");

        // Stored as text so the column stays readable when someone queries the table directly,
        // and so inserting a new policy value can't renumber the existing ones.
        builder.Property(e => e.RefundPolicy).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasIndex(e => e.Category);
        builder.HasIndex(e => e.StartsAt);

        builder.Ignore(e => e.TicketsRemaining);
    }
}
