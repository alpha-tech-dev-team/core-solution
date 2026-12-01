using Atlas.Application.Common;
using Atlas.Application.Features.IncidentCategories;
using Atlas.Application.Features.Menu;
using Atlas.Application.Features.Rooms;
using Atlas.Domain.Constants;
using Atlas.Domain.Enums;
using Atlas.Domain.Models;
using CoreSolution.Shared.Abstractions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CoreSolution.Integration.Tests.AtlasTests;

[Collection(nameof(IntegrationCollection))]
public sealed class ProblemCategoryTests(IntegrationFixture fixture)
{
    [Fact]
    public async Task ShowMenu_ReturnsCategoriesFromDatabase()
    {
        await using var atlas = await fixture.CreateAtlasServiceProviderAsync();
        using var scope = atlas.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ShowMenuMessage(8301, 1, PaginationLimits.FirstPage));

        Assert.True(result.IsSuccess);

        var buttons = result.Value!.ButtonRows!
            .SelectMany(row => row.Buttons)
            .ToList();

        Assert.Equal(3, buttons.Count);
        Assert.Contains(buttons, button => button.Text == IncidentCategoryConstants.Hardware.Name);
        Assert.Contains(buttons, button => button.Text == IncidentCategoryConstants.Software.Name);
        Assert.Contains(buttons, button => button.Text == IncidentCategoryConstants.Other.Name);
        Assert.All(buttons, button => Assert.StartsWith(CallbackConstants.CategoryPrefix, button.CallbackData));
    }

    [Fact]
    public async Task SelectProblemCategory_StoresChoiceAndShowsRoomMenu()
    {
        const long telegramUserId = 8302;

        await using var atlas = await fixture.CreateAtlasServiceProviderAsync();
        using var scope = atlas.CreateScope();

        var sessionService = scope.ServiceProvider.GetRequiredService<ISessionService>();

        await sessionService.SaveAccessCheckedSession(
            AtlasUserSession.Create(telegramUserId, nameof(WorkflowStep.ProblemCategorySelection)),
            CancellationToken.None);

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var categoryId = IncidentCategoryConstants.Hardware.Id;

        var result = await mediator.Send(new SelectProblemCategoryMessage(telegramUserId, 2, categoryId));

        Assert.True(result.IsSuccess);
        Assert.NotEmpty(result.Value!.ButtonRows!);

        var buttons = result.Value.ButtonRows!
            .SelectMany(row => row.Buttons)
            .ToList();

        var roomButtons = buttons
            .Where(button => button.CallbackData.StartsWith(CallbackConstants.RoomPrefix, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(roomButtons);
        Assert.All(roomButtons, button => Assert.StartsWith(CallbackConstants.RoomPrefix, button.CallbackData));

        var session = await sessionService.GetSession(telegramUserId, CancellationToken.None);

        var atlasSession = Assert.IsType<AtlasUserSession>(session);
        Assert.Equal(categoryId, atlasSession.IncidentCategoryId);
        Assert.Equal(nameof(WorkflowStep.RoomSelection), atlasSession.State);
    }

    [Fact]
    public async Task SelectProblemCategory_UnknownCategory_ReturnsFailure()
    {
        const long telegramUserId = 8303;

        await using var atlas = await fixture.CreateAtlasServiceProviderAsync();
        using var scope = atlas.CreateScope();

        await scope.ServiceProvider.GetRequiredService<ISessionService>()
            .SaveAccessCheckedSession(AtlasUserSession.Create(telegramUserId, nameof(WorkflowStep.ProblemCategorySelection)), CancellationToken.None);

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new SelectProblemCategoryMessage(telegramUserId, 3, Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(nameof(ErrorCode.IncidentCategoryNotFound), result.ErrorCode);
    }

    [Fact]
    public async Task SelectProblemCategory_InvalidRequest_IsRejectedByValidationBehavior()
    {
        await using var atlas = await fixture.CreateAtlasServiceProviderAsync();
        using var scope = atlas.CreateScope();

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(
            new SelectProblemCategoryMessage(0, 4, IncidentCategoryConstants.Hardware.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(nameof(ErrorCode.InvalidTelegramUserId), result.ErrorCode);
    }

    [Fact]
    public async Task ShowMenu_ReturnsFromRoomsToCategoriesAndClearsRoom()
    {
        const long telegramUserId = 8305;

        await using var atlas = await fixture.CreateAtlasServiceProviderAsync();
        using var scope = atlas.CreateScope();

        var sessionService = scope.ServiceProvider.GetRequiredService<ISessionService>();
        var session = AtlasUserSession.Create(telegramUserId, nameof(WorkflowStep.RoomSelection));
        session.IncidentCategoryId = IncidentCategoryConstants.Hardware.Id;
        session.RoomId = RoomConstants.Office204.Id;

        await sessionService.SaveAccessCheckedSession(session, CancellationToken.None);

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ShowMenuMessage(telegramUserId, 1, PaginationLimits.FirstPage));

        Assert.True(result.IsSuccess);

        var callbacks = result.Value!.ButtonRows!
            .SelectMany(row => row.Buttons)
            .Select(button => button.CallbackData)
            .ToList();

        Assert.Contains(callbacks, callback => callback.StartsWith(CallbackConstants.CategoryPrefix, StringComparison.Ordinal));

        var stored = await sessionService.GetSession(telegramUserId, CancellationToken.None);

        Assert.Equal(nameof(WorkflowStep.ProblemCategorySelection), stored!.State);
        Assert.Null(((AtlasUserSession)stored).RoomId);
    }

    [Fact]
    public async Task ShowRooms_HasButtonToChooseAnotherCategory()
    {
        const long telegramUserId = 8306;

        await using var atlas = await fixture.CreateAtlasServiceProviderAsync();
        using var scope = atlas.CreateScope();

        await scope.ServiceProvider.GetRequiredService<ISessionService>()
            .SaveAccessCheckedSession(AtlasUserSession.Create(telegramUserId, nameof(WorkflowStep.RoomSelection)), CancellationToken.None);

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ShowRoomsMessage(telegramUserId, 1, PaginationLimits.FirstPage));

        Assert.True(result.IsSuccess);

        var callbacks = result.Value!.ButtonRows!
            .SelectMany(row => row.Buttons)
            .Select(button => button.CallbackData)
            .ToList();

        Assert.Contains(
            callbacks,
            callback => callback.StartsWith(CallbackConstants.CategoryPagePrefix, StringComparison.Ordinal));
    }
}


