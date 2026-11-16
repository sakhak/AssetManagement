using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Entities;
using MediatR;

namespace AssetManagement.Application.Features.Settings;

public sealed record GetSettingsByTypeCodeQuery(string TypeCode) : IQuery<Result<List<Setting>>>;

public sealed class GetSettingsByTypeCodeQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetSettingsByTypeCodeQuery, Result<List<Setting>>>
{
    public async Task<Result<List<Setting>>> Handle(GetSettingsByTypeCodeQuery request, CancellationToken ct) =>
        Result<List<Setting>>.Success(
            await uow.Settings.GetActiveByTypeCodeAsync(request.TypeCode, ct),
            ApplicationConstants.MessageResponse.Got);
}
