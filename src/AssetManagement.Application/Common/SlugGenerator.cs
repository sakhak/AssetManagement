using AssetManagement.Application.Abstractions.Persistence;

namespace AssetManagement.Application.Common;

public interface ISlugGenerator
{
    Task<string> GenerateUniqueAssetSlugAsync(CancellationToken ct);
}

public class SlugGenerator(IUnitOfWork uow) : ISlugGenerator
{
    public async Task<string> GenerateUniqueAssetSlugAsync(CancellationToken ct)
    {
        string slug;
        do
        {
            slug = Utils.GenerateBase62Id();
        } while (await uow.Assets.SlugExistsAsync(slug, ct));

        return slug;
    }
}
