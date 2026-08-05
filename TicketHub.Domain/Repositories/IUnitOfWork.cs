namespace TicketHub.Domain.Repositories;

/// <summary>
/// A single commit point, so the domain can persist changes without referencing EF Core and so one
/// commit can span work done through several repositories. Deliberately not the full Unit of Work
/// pattern — the DbContext already is one; this is dependency inversion.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Throws <see cref="Exceptions.ConcurrencyConflictException"/> if a row this operation read
    /// was changed by someone else before it could be written back.
    /// </summary>
    Task SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Abandons everything read or changed so far, so the next read comes from the store rather
    /// than from what this operation already had in hand. Used between retries of a conflict.
    /// </summary>
    void DiscardChanges();
}
