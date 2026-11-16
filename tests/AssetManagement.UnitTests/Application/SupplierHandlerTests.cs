using AssetManagement.Application.Features.Suppliers;
using AssetManagement.Domain.Enums;
using AssetManagement.UnitTests.Support;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class SupplierHandlerTests
{
    private static SupplierInput Input(string name = "Dell Cambodia", string phone = "012345678", string? email = "sales@dell.com") =>
        new(name, "Sok Dara", "Phnom Penh", null, phone, email, null);

    [Fact]
    public async Task Create_TrimsValues_SetsActive_AndRejectsDuplicates()
    {
        var (db, uow) = TestDb.CreateUow();
        var handler = new CreateSupplierCommandHandler(uow);

        var created = await handler.Handle(new CreateSupplierCommand(Input(" Dell Cambodia "), "me"), default);
        var duplicate = await handler.Handle(new CreateSupplierCommand(Input("dell cambodia"), "me"), default);

        created.Succeeded.Should().BeTrue();
        created.Data.FullName.Should().Be("Dell Cambodia");
        created.Data.Status.Should().Be(BaseStatus.Active);
        created.Data.CreatedBy.Should().Be("me");
        duplicate.Succeeded.Should().BeFalse();
        (await db.Supplier.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_SameNameDifferentPhone_IsAllowed()
    {
        var (_, uow) = TestDb.CreateUow();
        var handler = new CreateSupplierCommandHandler(uow);

        await handler.Handle(new CreateSupplierCommand(Input(), "me"), default);
        var second = await handler.Handle(new CreateSupplierCommand(Input(phone: "099999999"), "me"), default);

        second.Succeeded.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "012", "a@b.com")]
    [InlineData("Name", "", "a@b.com")]
    [InlineData("Name", "012", "not-an-email")]
    public void Validator_RejectsInvalidInput(string name, string phone, string email) =>
        new CreateSupplierCommandValidator().Validate(new CreateSupplierCommand(Input(name, phone, email), null)).IsValid.Should().BeFalse();

    [Fact]
    public void Validator_AcceptsMissingEmail() =>
        new CreateSupplierCommandValidator().Validate(new CreateSupplierCommand(Input(email: null), null)).IsValid.Should().BeTrue();

    [Fact]
    public async Task Update_ChangesFields_AndStatus_ButNotIntoAnotherSuppliersIdentity()
    {
        var (_, uow) = TestDb.CreateUow();
        var create = new CreateSupplierCommandHandler(uow);
        var first = (await create.Handle(new CreateSupplierCommand(Input("A Supplier", "111"), "me"), default)).Data;
        await create.Handle(new CreateSupplierCommand(Input("B Supplier", "222"), "me"), default);
        var update = new UpdateSupplierCommandHandler(uow);

        var ok = await update.Handle(new UpdateSupplierCommand(first.Id, Input("A Supplier Ltd", "111"), false, "editor"), default);
        var clash = await update.Handle(new UpdateSupplierCommand(first.Id, Input("B Supplier", "222"), true, "editor"), default);
        var missing = await update.Handle(new UpdateSupplierCommand(Guid.NewGuid(), Input(), true, "editor"), default);

        ok.Succeeded.Should().BeTrue();
        ok.Data.FullName.Should().Be("A Supplier Ltd");
        ok.Data.Status.Should().Be(BaseStatus.Inactive);
        ok.Data.ModifiedBy.Should().Be("editor");
        clash.Succeeded.Should().BeFalse();
        missing.Status.Should().Be(HttpStatus.NotFound);
    }

    [Fact]
    public async Task SetStatus_TogglesActive()
    {
        var (_, uow) = TestDb.CreateUow();
        var supplier = (await new CreateSupplierCommandHandler(uow).Handle(new CreateSupplierCommand(Input(), "me"), default)).Data;
        var handler = new SetSupplierStatusCommandHandler(uow);

        (await handler.Handle(new SetSupplierStatusCommand(supplier.Id, false, "me"), default)).Data.Status.Should().Be(BaseStatus.Inactive);
        (await handler.Handle(new SetSupplierStatusCommand(supplier.Id, true, "me"), default)).Data.Status.Should().Be(BaseStatus.Active);
    }

    [Fact]
    public async Task Paged_SearchesAcrossFields_FiltersStatus_AndCounts()
    {
        var (_, uow) = TestDb.CreateUow();
        var create = new CreateSupplierCommandHandler(uow);
        await create.Handle(new CreateSupplierCommand(Input("Dell Cambodia", "111"), "me"), default);
        var hp = (await create.Handle(new CreateSupplierCommand(
            new SupplierInput("HP Partner", "Chan Vanna", "Siem Reap", null, "222", "hp@partner.com", null), "me"), default)).Data;
        await new SetSupplierStatusCommandHandler(uow).Handle(new SetSupplierStatusCommand(hp.Id, false, "me"), default);
        var query = new GetSuppliersPagedQueryHandler(uow);

        var byContact = await query.Handle(new GetSuppliersPagedQuery("vanna", null, 1, 10), default);
        var inactive = await query.Handle(new GetSuppliersPagedQuery(null, BaseStatus.Inactive, 1, 10), default);
        var all = await query.Handle(new GetSuppliersPagedQuery(null, null, 1, 1), default);
        var counts = await new GetSupplierCountsQueryHandler(uow).Handle(new GetSupplierCountsQuery(), default);
        var active = await new GetActiveSuppliersQueryHandler(uow).Handle(new GetActiveSuppliersQuery(), default);

        byContact.Data.Should().ContainSingle().Which.FullName.Should().Be("HP Partner");
        inactive.TotalCount.Should().Be(1);
        all.TotalCount.Should().Be(2);
        all.Data.Should().HaveCount(1);
        counts.Should().Be(new AssetManagement.Application.Abstractions.Persistence.SupplierCounts(2, 1, 1));
        active.Should().ContainSingle().Which.FullName.Should().Be("Dell Cambodia");
    }
}
