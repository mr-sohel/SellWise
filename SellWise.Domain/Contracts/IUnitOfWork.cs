namespace SellWise.Domain.Contracts;

/// <summary>
/// Commits the changes staged through the repositories. The application-level unit of work
/// adds repositories and transaction control on top of this.
/// </summary>
public interface IUnitOfWork {
    void Save();

    Task SaveAsync(CancellationToken cancellationToken);
}
