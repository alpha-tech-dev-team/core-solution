using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Application.Messages;
using CoreSolution.Shared.TgBot.Abstractions;
using CoreSolution.Shared.TgBot.BotHandlers;
using Identity.Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Pandora.Domain.Constants;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using Xunit;

namespace CoreSolution.Integration.Tests.Shared;

[Collection(nameof(IntegrationCollection))]
public sealed class StartCommandTests(IntegrationFixture fixture)
{
    private const string PhoneRequestText = "Отправьте номер телефона";

    [Fact]
    public async Task StartCommand_AuthorizedUser_ShowsServicesWithoutContactRequest()
    {
        const long telegramUserId = 8517;
        const string phone = "+79995550401";

        await fixture.SeedPendingUserAsync(phone, PandoraConstants.ServiceName);
        await using var provider = await fixture.CreatePandoraServiceProviderAsync();
        await fixture.SeedPandoraPermissionAsync(telegramUserId, "TestService");
        await ActivateAsync(provider, telegramUserId, phone);

        var notifications = await SendStartAsync(provider, telegramUserId);

        Assert.NotNull(notifications.LastMessageText);
        Assert.DoesNotContain(PhoneRequestText, notifications.LastMessageText);
        Assert.False(notifications.LastMessageRequestedContact);
    }

    [Fact]
    public async Task StartCommand_UserWithoutSession_RequestsContact()
    {
        const long telegramUserId = 8518;

        await using var provider = await fixture.CreatePandoraServiceProviderAsync();

        var notifications = await SendStartAsync(provider, telegramUserId);

        Assert.True(notifications.LastMessageRequestedContact);
        Assert.Contains(PhoneRequestText, notifications.LastMessageText);
    }

    [Fact]
    public async Task StartCommand_BlockedUserWithSession_ShowsBlockedMessageWithoutContactRequest()
    {
        const long telegramUserId = 8519;
        const string phone = "+79995550402";
        const string BlockedText = "заблокирован";

        await fixture.SeedPendingUserAsync(phone, PandoraConstants.ServiceName);
        await using var provider = await fixture.CreatePandoraServiceProviderAsync();
        await ActivateAsync(provider, telegramUserId, phone);
        await fixture.SetUserStatusAsync(phone, UserStatus.Blocked);

        var notifications = await SendStartAsync(provider, telegramUserId);

        Assert.NotNull(notifications.LastMessageText);
        Assert.Contains(BlockedText, notifications.LastMessageText);
        Assert.False(notifications.LastMessageRequestedContact);
    }

    private static async Task ActivateAsync(IServiceProvider provider, long telegramUserId, string phone)
    {
        using var scope = provider.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
            .Send(new SubmitPhoneMessage(telegramUserId, MessageId: 1, phone), CancellationToken.None);

        Assert.True(result.IsSuccess, result.ErrorCode);
    }

    private static async Task<RecordingNotificationService> SendStartAsync(IServiceProvider provider, long telegramUserId)
    {
        using var scope = provider.CreateScope();
        var notifications = new RecordingNotificationService();
        var handler = new ContactBotHandler(
            notifications,
            scope.ServiceProvider.GetRequiredService<IMediator>(),
            scope.ServiceProvider.GetRequiredService<IUserErrorMapper>());

        await handler.HandleAsync(CreateStartUpdate(telegramUserId), CancellationToken.None);

        return notifications;
    }

    private static Update CreateStartUpdate(long telegramUserId)
    {
        return new Update
        {
            Id = 1,
            Message = new Message
            {
                Text = "/start",
                Chat = new Chat { Id = telegramUserId },
                From = new User { Id = telegramUserId }
            }
        };
    }

    private sealed class RecordingNotificationService : ITelegramNotificationService
    {
        public bool LastMessageRequestedContact { get; private set; }

        public string? LastMessageText { get; private set; }

        public Task<Message> SendMessageAsync(
            long chatId,
            string text,
            ReplyMarkup? replyMarkup = null,
            CancellationToken cancellationToken = default,
            TelegramSendOptions? sendOptions = null)
        {
            LastMessageText = text;
            LastMessageRequestedContact = replyMarkup is ReplyKeyboardMarkup keyboard
                && keyboard.Keyboard.SelectMany(row => row).Any(button => button.RequestContact);

            return Task.FromResult(new Message());
        }

        public Task<Message> SendAlertAsync(long chatId, string text, ReplyMarkup? replyMarkup = null, CancellationToken cancellationToken = default)
        {
            return SendMessageAsync(chatId, text, replyMarkup, cancellationToken);
        }

        public Task<Message> EditMessageAsync(long chatId, int messageId, string text, InlineKeyboardMarkup? replyMarkup = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Message());
        }

        public Task DeleteMessageAsync(long chatId, int messageId, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
