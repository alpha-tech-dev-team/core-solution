using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Application.Messages;
using CoreSolution.Shared.Results;
using Identity.Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Pandora.Domain.Enums;
using Xunit;

namespace CoreSolution.Integration.Tests.PandoraTests;

[Collection(nameof(IntegrationCollection))]
public sealed class StartCommandTests(IntegrationFixture fixture)
{
    private const int MessageId = 1;
    private const string PermittedItem = "TestService";
    private const string OtherItem = "OtherService";

    [Fact]
    public async Task Start_WhenUserConfirmed_ReturnsServiceMenuInsteadOfContactRequest()
    {
        const long telegramUserId = 8401;
        const string phone = "+79995550401";

        await fixture.SeedPendingUserAsync(phone, "Pandora");
        await fixture.SetTelegramUserAsync(phone, telegramUserId, UserStatus.Active);
        await fixture.SeedPandoraPermissionAsync(telegramUserId, PermittedItem);

        var result = await SendStartAsync(telegramUserId);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.RequestContact);

        var button = Assert.Single(result.Value.ButtonRows!.SelectMany(row => row.Buttons));
        Assert.Equal(PermittedItem, button.Text);
        Assert.Equal("service:" + PermittedItem, button.CallbackData);
    }

    [Fact]
    public async Task Start_WhenCatalogHasMoreItems_ShowsOnlyPermittedOnes()
    {
        const long telegramUserId = 8402;
        const string phone = "+79995550402";

        await fixture.SeedPendingUserAsync(phone, "Pandora");
        await fixture.SetTelegramUserAsync(phone, telegramUserId, UserStatus.Active);
        await fixture.SeedPandoraPermissionAsync(telegramUserId, PermittedItem);

        var result = await SendStartAsync(
            telegramUserId,
            new Dictionary<string, string?>
            {
                ["Pandora:Secrets:Items:1:Name"] = OtherItem
            });

        Assert.True(result.IsSuccess);

        var buttons = result.Value!.ButtonRows!.SelectMany(row => row.Buttons).ToList();
        Assert.Equal(PermittedItem, Assert.Single(buttons).Text);
    }

    [Fact]
    public async Task Start_WhenUserConfirmed_SavesServiceSelectionSession()
    {
        const long telegramUserId = 8403;
        const string phone = "+79995550403";

        await fixture.SeedPendingUserAsync(phone, "Pandora");
        await fixture.SetTelegramUserAsync(phone, telegramUserId, UserStatus.Active);

        _ = await SendStartAsync(telegramUserId);

        await using var provider = await fixture.CreatePandoraServiceProviderAsync();
        using var scope = provider.CreateScope();
        var session = await scope.ServiceProvider.GetRequiredService<ISessionService>()
            .GetSession(telegramUserId, CancellationToken.None);

        Assert.NotNull(session);
        Assert.Equal(nameof(WorkflowStep.ServiceSelection), session.State);
    }

    [Fact]
    public async Task Start_WhenUserNotConfirmed_RequestsContact()
    {
        const long telegramUserId = 8404;
        const string phone = "+79995550404";

        await fixture.SeedPendingUserAsync(phone, "Pandora");

        var result = await SendStartAsync(telegramUserId);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.RequestContact);
        Assert.Null(result.Value.ButtonRows);
    }

    [Fact]
    public async Task Start_WhenUserBlocked_ReturnsUserBlockedWithoutContactRequest()
    {
        const long telegramUserId = 8405;
        const string phone = "+79995550405";

        await fixture.SeedPendingUserAsync(phone, "Pandora");
        await fixture.SetTelegramUserAsync(phone, telegramUserId, UserStatus.Blocked);

        var result = await SendStartAsync(telegramUserId);

        Assert.False(result.IsSuccess);
        Assert.Equal("UserBlocked", result.ErrorCode);
    }

    [Fact]
    public async Task Start_WhenUserConfirmedWithoutPermissions_ReturnsNoServicesText()
    {
        const long telegramUserId = 8406;
        const string phone = "+79995550406";

        await fixture.SeedPendingUserAsync(phone, "Pandora");
        await fixture.SetTelegramUserAsync(phone, telegramUserId, UserStatus.Active);

        var result = await SendStartAsync(telegramUserId);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.ButtonRows);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.Text));
    }

    private async Task<Result<CoreSolution.Shared.Models.WorkflowResponse>> SendStartAsync(
        long telegramUserId,
        IReadOnlyDictionary<string, string?>? overrides = null)
    {
        await using var provider = overrides is null
            ? await fixture.CreatePandoraServiceProviderAsync()
            : await fixture.CreatePandoraServiceProviderAsync(overrides);

        using var scope = provider.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<IMediator>()
            .Send(new SubmitPhoneMessage(telegramUserId, MessageId), CancellationToken.None);
    }
}
