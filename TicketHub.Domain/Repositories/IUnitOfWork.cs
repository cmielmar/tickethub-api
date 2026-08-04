namespace TicketHub.Domain.Repositories;

/// <summary>
/// A single commit point, so the domain can persist changes without referencing EF Core and so one
/// commit can span work done through several repositories. Deliberately not the full Unit of Work
/// pattern — the DbContext already is one; this is dependency inversion.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}
