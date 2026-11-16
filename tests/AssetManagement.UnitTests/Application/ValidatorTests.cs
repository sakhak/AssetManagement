using AssetManagement.Application.Features.Assets;
using AssetManagement.Application.Features.Movements;
using FluentValidation.TestHelper;

namespace AssetManagement.UnitTests.Application;

public class ValidatorTests
{
    private static CreateAssetCommand ValidCreate() => new()
    {
        AssetNumber = "A-1",
        AssetName = "Laptop",
        Department = "IT",
        Description = "desc",
        Status = "In Use",
        Location = "HO"
    };

    [Fact]
    public void CreateAsset_Valid_Passes() =>
        new CreateAssetCommandValidator().TestValidate(ValidCreate()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void CreateAsset_MissingName_Fails() =>
        new CreateAssetCommandValidator().TestValidate(ValidCreate() with { AssetName = "" })
            .ShouldHaveValidationErrorFor(x => x.AssetName);

    [Fact]
    public void CreateAsset_TooLongNumber_Fails() =>
        new CreateAssetCommandValidator().TestValidate(ValidCreate() with { AssetNumber = new string('x', 151) })
            .ShouldHaveValidationErrorFor(x => x.AssetNumber);

    [Fact]
    public void CreateAsset_ImageOver5Mb_Fails()
    {
        var command = ValidCreate() with { ImageData = new byte[5 * 1024 * 1024 + 1] };

        new CreateAssetCommandValidator().TestValidate(command).ShouldHaveAnyValidationError();
    }

    [Fact]
    public void UpdateAsset_RequiresId() =>
        new UpdateAssetCommandValidator().TestValidate(new UpdateAssetCommand { Id = 0 })
            .ShouldHaveValidationErrorFor(x => x.Id);

    [Fact]
    public void AcceptMovement_RequiresTrackingCodeAndName()
    {
        var result = new AcceptMovementCommandValidator().TestValidate(new AcceptMovementCommand("", "", null));

        result.ShouldHaveValidationErrorFor(x => x.TrackingCode);
        result.ShouldHaveValidationErrorFor(x => x.AcceptedBy);
    }
}
