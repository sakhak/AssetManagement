using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Enums;
using MediatR;

namespace AssetManagement.Application.Features.Assets;

public sealed record DeleteAssetCommand(int Id) : ICommand<Result>;

public sealed class DeleteAssetCommandHandler(IUnitOfWork uow) : IRequestHandler<DeleteAssetCommand, Result>
{
    public async Task<Result> Handle(DeleteAssetCommand request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.Id, ct);
        if (asset is null)
            return Result.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        asset.Deleted = 1;
        asset.UpdatedAt = DateTime.Now;
        await uow.SaveChangesAsync(ct);

        return Result.Success(ApplicationConstants.MessageResponse.Deleted);
    }
}
