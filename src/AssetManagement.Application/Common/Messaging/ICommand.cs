using MediatR;

namespace AssetManagement.Application.Common.Messaging;

public interface ITransactionalRequest;

public interface ICommand<out TResponse> : IRequest<TResponse>, ITransactionalRequest;

public interface IQuery<out TResponse> : IRequest<TResponse>;
