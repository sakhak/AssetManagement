using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using MediatR;

namespace AssetManagement.Application.Common.Behaviors;

public class TransactionBehavior<TRequest, TResponse>(IUnitOfWork uow)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull, ITransactionalRequest
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        await uow.BeginTransactionAsync(ct);
        try
        {
            var response = await next();

            if (response is Result { Succeeded: false })
                await uow.RollbackTransactionAsync(ct);
            else
                await uow.CommitTransactionAsync(ct);

            return response;
        }
        catch
        {
            await uow.RollbackTransactionAsync(ct);
            throw;
        }
    }
}
