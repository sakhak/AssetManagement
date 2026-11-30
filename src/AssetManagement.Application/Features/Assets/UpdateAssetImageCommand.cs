using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using MediatR;

namespace AssetManagement.Application.Features.Assets;

public sealed record UpdateAssetImageCommand(
    int AssetId,
    byte[] ImageData,
    string FileName,
    string ContentType) : ICommand<Result<Asset>>;

public sealed class UpdateAssetImageCommandHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateAssetImageCommand, Result<Asset>>
{
    public async Task<Result<Asset>> Handle(UpdateAssetImageCommand request, CancellationToken ct)
    {
        var asset = await uow.Assets.FindAsync(request.AssetId, ct);
        if (asset is null || asset.Deleted != 0)
            return Result<Asset>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        asset.File = new FileStorage
        {
            FileName = request.FileName,
            FileType = request.ContentType,
            FileData = request.ImageData,
            UploadDate = DateTime.Now
        };

        await uow.SaveChangesAsync(ct);

        return Result<Asset>.Success(asset, ApplicationConstants.MessageResponse.Updated);
    }
}
