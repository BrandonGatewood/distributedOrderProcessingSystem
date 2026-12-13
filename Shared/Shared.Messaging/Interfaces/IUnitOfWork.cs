namespace Shared.Messaging.Interfaces;

public interface IUnitOfWork
{
    Task<ITransactionScope> BeginTransactionAsync(
        CancellationToken cancellationToken);
}