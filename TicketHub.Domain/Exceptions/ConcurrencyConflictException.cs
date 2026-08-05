namespace TicketHub.Domain.Exceptions;

/// <summary>
/// Raised when a row was changed by someone else between this operation reading it and writing it
/// back. Infrastructure translates the provider's own concurrency failure into this, so the domain
/// can retry without referencing EF Core.
///
/// Derives from <see cref="ConflictException"/> deliberately: if the retries are exhausted, losing
/// a race for the last ticket is a 409 for the same reason being sold out is, and the caller has
/// no use for the distinction.
/// </summary>
public class ConcurrencyConflictException : ConflictException
{
    public ConcurrencyConflictException(string message) : base(message)
    {
    }
}
