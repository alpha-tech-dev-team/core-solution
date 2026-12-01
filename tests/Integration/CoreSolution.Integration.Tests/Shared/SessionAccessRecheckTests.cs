using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Application.Behaviors;
using CoreSolution.Shared.Application.Messages;
using CoreSolution.Shared.Constants;
using CoreSolution.Shared.Models;
using CoreSolution.Shared.Results;
using Identity.Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pandora.Domain.Constants;
using Pandora.Domain.Enums;
using Pandora.TgBot.Application.Features.Credentials;
using Xunit;

namespace CoreSolution.Integration.Tests.Shared;

[Collection(nameof(IntegrationCollection))]
public sealed class SessionAccessRecheckTests(IntegrationFixture fixture)
{
    private const int MessageId = 1;
    private const string ItemId = "TestService";

    [Fact]
    public async Task BlockedUser_WithExistingSession_LosesAccessAndSessionOnNextAction()
    {
        const long telegramUserId = 8501;
        const string phone = "+70000008123";

        await fixture.SeedPendingUserAsync(phone, PandoraConstants.ServiceName);
        await using var provider = await CreateProviderWithInstantRecheckAsync();
        await ActivateAsync(provider, telegramUserId, phone);

        await fixture.SetUserStatusAsync(phone, UserStatus.Blocked);

        var result = await SendCredentialsAsync(provider, telegramUserId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.UserBlocked, result.ErrorCode);
        Assert.Null(await GetSessionAsync(provider, telegramUserId));
    }

    [Fact]
    public async Task UserWithoutRoles_WithExistingSession_LosesAccessAndSessionOnNextAction()
    {
        const long telegramUserId = 8502;
        const string phone = "+70000008456";

        await fixture.SeedPendingUserAsync(phone, PandoraConstants.ServiceName);
        await using var provider = await CreateProviderWithInstantRecheckAsync();
        await ActivateAsync(provider, telegramUserId, phone);

        await fixture.RemoveUserRolesAsync(phone);

        var result = await SendCredentialsAsync(provider, telegramUserId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.AccessNotConfirmed, result.ErrorCode);
        Assert.Null(await GetSessionAsync(provider, telegramUserId));
    }

    [Fact]
    public async Task UserWithSession_WhenIdentityIsUnavailable_KeepsSession()
    {
        const long telegramUserId = 8503;

        await using var provider = await CreateProviderWithInstantRecheckAsync(services =>
        {
            services.RemoveAll<IIdentityClient>();
            services.AddSingleton<IIdentityClient>(new UnavailableIdentityClient());
        });

        using (var scope = provider.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ISessionService>().SaveSession(
                UserSession.Create(telegramUserId, nameof(WorkflowStep.ServiceSelection)),
                CancellationToken.None);
        }

        var result = await SendCredentialsAsync(provider, telegramUserId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.SessionTemporarilyUnavailable, result.ErrorCode);
        Assert.NotNull(await GetSessionAsync(provider, telegramUserId));
    }

    private Task<ServiceProvider> CreateProviderWithInstantRecheckAsync(Action<IServiceCollection>? configureServices = null)
    {
        return fixture.CreatePandoraServiceProviderAsync(services =>
        {
            services.RemoveAll<SessionBehaviorOptions>();
            services.AddSingleton(new SessionBehaviorOptions(
                nameof(WorkflowStep.ServiceSelection),
                PandoraConstants.ServiceName)
            {
                AccessRecheckInterval = TimeSpan.Zero
            });

            configureServices?.Invoke(services);
        });
    }

    private static async Task ActivateAsync(IServiceProvider provider, long telegramUserId, string phone)
    {
        using var scope = provider.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
            .Send(new SubmitPhoneMessage(telegramUserId, MessageId, phone), CancellationToken.None);

        Assert.True(result.IsSuccess, result.ErrorCode);
    }

    private static async Task<Result<WorkflowResponse>> SendCredentialsAsync(IServiceProvider provider, long telegramUserId)
    {
        using var scope = provider.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<IMediator>()
            .Send(new GetCredentialsMessage(telegramUserId, MessageId, ItemId), CancellationToken.None);
    }

    private static async Task<UserSession?> GetSessionAsync(IServiceProvider provider, long telegramUserId)
    {
        using var scope = provider.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ISessionService>()
            .GetSession(telegramUserId, CancellationToken.None);
    }

    private sealed class UnavailableIdentityClient : IIdentityClient
    {
        public Task<string?> ActivateUser(long telegramUserId, string phone, CancellationToken cancellationToken)
        {
            return Task.FromResult<string?>(ErrorCodes.ServiceTemporarilyUnavailable);
        }

        public Task<string?> CheckUser(long telegramUserId, string access, CancellationToken cancellationToken)
        {
            return Task.FromResult<string?>(ErrorCodes.ServiceTemporarilyUnavailable);
        }
    }
}
