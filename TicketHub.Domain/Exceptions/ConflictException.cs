namespace TicketHub.Domain.Exceptions;

/// <summary>
/// Raised when a request conflicts with the current state of the resource
/// (e.g. cancelling an already-cancelled order, ordering more tickets than remain).
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
