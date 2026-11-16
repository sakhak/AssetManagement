using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Behaviors;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using FluentValidation;
using MediatR;
using NSubstitute;

namespace AssetManagement.UnitTests.Application;

public class BehaviorTests
{
    private sealed record TestCommand(string Name) : ICommand<Result>;

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator() => RuleFor(x => x.Name).NotEmpty();
    }

    [Fact]
    public async Task Validation_Throws_WhenInvalid()
    {
        var behavior = new ValidationBehavior<TestCommand, Result>([new TestCommandValidator()]);

        var act = () => behavior.Handle(new TestCommand(""), () => Task.FromResult(Result.Success()), default);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Validation_CallsNext_WhenValid()
    {
        var behavior = new ValidationBehavior<TestCommand, Result>([new TestCommandValidator()]);

        var result = await behavior.Handle(new TestCommand("x"), () => Task.FromResult(Result.Success("ok")), default);

        result.Message.Should().Be("ok");
    }

    [Fact]
    public async Task Transaction_Commits_OnSuccess()
    {
        var uow = Substitute.For<IUnitOfWork>();
        var behavior = new TransactionBehavior<TestCommand, Result>(uow);

        await behavior.Handle(new TestCommand("x"), () => Task.FromResult(Result.Success()), default);

        await uow.Received(1).BeginTransactionAsync(Arg.Any<CancellationToken>());
        await uow.Received(1).CommitTransactionAsync(Arg.Any<CancellationToken>());
        await uow.DidNotReceive().RollbackTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Transaction_RollsBack_OnFailedResult()
    {
        var uow = Substitute.For<IUnitOfWork>();
        var behavior = new TransactionBehavior<TestCommand, Result>(uow);

        await behavior.Handle(new TestCommand("x"), () => Task.FromResult(Result.Fail("bad")), default);

        await uow.Received(1).RollbackTransactionAsync(Arg.Any<CancellationToken>());
        await uow.DidNotReceive().CommitTransactionAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Transaction_RollsBack_AndRethrows_OnException()
    {
        var uow = Substitute.For<IUnitOfWork>();
        var behavior = new TransactionBehavior<TestCommand, Result>(uow);

        var act = () => behavior.Handle(new TestCommand("x"), () => throw new InvalidOperationException("boom"), default);

        await act.Should().ThrowAsync<InvalidOperationException>();
        await uow.Received(1).RollbackTransactionAsync(Arg.Any<CancellationToken>());
    }
}
