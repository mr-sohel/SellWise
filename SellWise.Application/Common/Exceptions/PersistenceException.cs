namespace SellWise.Application.Common.Exceptions;

/// <summary>
/// Raised by the Unit of Work when EF Core reports a database conflict (for example the
/// unique idempotency index). Application handlers can react without referencing EF Core.
/// </summary>
public sealed class PersistenceException : Exception
{
    public PersistenceException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
