using AssetManagement.Application.Features.Depreciation;
using AssetManagement.Application.Features.Onboarding;
using FluentValidation.TestHelper;

namespace AssetManagement.UnitTests.Application;

public class OnboardingValidatorTests
{
    private static CreatePurchaseOrderCommand Po(List<PurchaseOrderLineInput> lines) =>
        new("Vendor", null, null, "USD", null, lines, null);

    [Fact]
    public void Po_RequiresVendorAndLines()
    {
        var validator = new CreatePurchaseOrderCommandValidator();

        validator.TestValidate(Po([])).ShouldHaveValidationErrorFor(x => x.Lines);
        validator.TestValidate(Po([new() { Description = "x", Quantity = 1, UnitCost = 1 }]) with { VendorName = "" })
            .ShouldHaveValidationErrorFor(x => x.VendorName);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, -1)]
    public void Po_LineQuantityMustBePositive_AndCostNotNegative(int quantity, decimal cost)
    {
        var result = new CreatePurchaseOrderCommandValidator()
            .TestValidate(Po([new() { Description = "x", Quantity = quantity, UnitCost = cost }]));

        result.ShouldHaveAnyValidationError();
    }

    [Fact]
    public void Grn_RejectsDuplicateLines()
    {
        var command = new CreateGoodsReceiptCommand(1, null, null, null,
            [new() { PurchaseOrderLineId = 5, QuantityReceived = 1 }, new() { PurchaseOrderLineId = 5, QuantityReceived = 2 }], null);

        new CreateGoodsReceiptCommandValidator().TestValidate(command).ShouldHaveAnyValidationError();
    }

    [Fact]
    public void Tag_RejectsDuplicateNumbersWithinRequest()
    {
        var command = new TagAssetsFromGoodsReceiptCommand(1,
            [new() { AssetNumber = "A-1", Department = "IT", Location = "HQ" }, new() { AssetNumber = "a-1", Department = "IT", Location = "HQ" }],
            null, null);

        new TagAssetsFromGoodsReceiptCommandValidator().TestValidate(command).ShouldHaveAnyValidationError();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(36, 101)]
    [InlineData(1201, 0)]
    public void Profile_LifeAndSalvageRanges(int life, decimal salvage) =>
        new CreateDepreciationProfileCommandValidator()
            .TestValidate(new CreateDepreciationProfileCommand("X", "X", life, salvage, null))
            .ShouldHaveAnyValidationError();
}
