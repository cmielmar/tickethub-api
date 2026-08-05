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

        // Optimistic concurrency on TicketsSold, using the xmin system column PostgreSQL already
        // maintains on every row. Nothing is added to the table and nothing is added to Event —
        // it's a shadow property, so the domain stays free of a persistence concern.
        //
        // The UPDATE then carries "WHERE Id = @id AND xmin = @readVersion", so a second
        // transaction working from the same stale read of TicketsSold affects zero rows and EF
        // raises DbUpdateConcurrencyException instead of silently overwriting the first.
        builder.Property<uint>("Version")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
    }
}
