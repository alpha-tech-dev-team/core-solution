using Atlas.Application.Behaviors;
using Atlas.Domain.Enums;
using CoreSolution.Shared.Results;
using FluentValidation;
using Xunit;

namespace CoreSolution.Integration.Tests.AtlasTests;

public sealed class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_ErrorCodeMissingFromTextKeys_ReturnsThatCode()
    {
        var behavior = new ValidationBehavior<ProbeMessage, Result<string>>(
            [new UnmappedCodeValidator()]);

        var result = await behavior.Handle(new ProbeMessage(null), _ => Task.FromResult(Result<string>.Success("ok")), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(nameof(ErrorCode.AccessDenied), result.ErrorCode);
    }

    [Fact]
    public async Task Handle_ErrorCodeOutsideEnum_ReturnsValidationFailed()
    {
        var behavior = new ValidationBehavior<ProbeMessage, Result<string>>(
            [new UnknownCodeValidator()]);

        var result = await behavior.Handle(new ProbeMessage(null), _ => Task.FromResult(Result<string>.Success("ok")), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(nameof(ErrorCode.ValidationFailed), result.ErrorCode);
    }

    [Fact]
    public async Task Handle_DefaultValidatorErrorCode_ReturnsValidationFailed()
    {
        var behavior = new ValidationBehavior<ProbeMessage, Result<string>>(
            [new DefaultCodeValidator()]);

        var result = await behavior.Handle(new ProbeMessage(null), _ => Task.FromResult(Result<string>.Success("ok")), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(nameof(ErrorCode.ValidationFailed), result.ErrorCode);
    }

    [Fact]
    public async Task Handle_NullErrorCode_ReturnsValidationFailed()
    {
        var behavior = new ValidationBehavior<ProbeMessage, Result<string>>(
            [new NullCodeValidator()]);

        var result = await behavior.Handle(new ProbeMessage(null), _ => Task.FromResult(Result<string>.Success("ok")), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(nameof(ErrorCode.ValidationFailed), result.ErrorCode);
    }

    public sealed record ProbeMessage(string? Value);

    private sealed class UnmappedCodeValidator : AbstractValidator<ProbeMessage>
    {
        public UnmappedCodeValidator()
        {
            RuleFor(message => message.Value)
                .NotNull()
                .WithErrorCode(nameof(ErrorCode.AccessDenied));
        }
    }

    private sealed class DefaultCodeValidator : AbstractValidator<ProbeMessage>
    {
        public DefaultCodeValidator()
        {
            RuleFor(message => message.Value).NotNull();
        }
    }

    private sealed class NullCodeValidator : AbstractValidator<ProbeMessage>
    {
        public NullCodeValidator()
        {
            RuleFor(message => message.Value).Custom((value, context) => context.AddFailure("msg"));
        }
    }

    private sealed class UnknownCodeValidator : AbstractValidator<ProbeMessage>
    {
        public UnknownCodeValidator()
        {
            RuleFor(message => message.Value)
                .NotNull()
                .WithErrorCode("TotallyUnknown");
        }
    }
}
