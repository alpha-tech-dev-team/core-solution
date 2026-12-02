using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Enums;
using CoreSolution.Shared.TgBot.Abstractions;
using CoreSolution.Shared.TgBot.BotHandlers;
using CoreSolution.Shared.TgBot.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pandora.TgBot;
using Pandora.TgBot.BotHandlers;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using Xunit;

namespace CoreSolution.Integration.Tests.PandoraTests;

public sealed class StartHintBotHandlerTests
{
    [Fact]
    public void Warning_CanHandle_PlainTextMessage()
    {
        var handler = CreateHandler(new RecordingNotificationService(), new StubLocalizer("подсказка"));

        Assert.True(handler.CanHandle(CreateTextUpdate("привет")));
    }

    [Fact]
    public void StartHint_CanHandle_IgnoresCallbackQuery()
    {
        var handler = CreateHandler(new RecordingNotificationService(), new StubLocalizer("подсказка"));

        var update = new Update
        {
            CallbackQuery = new CallbackQuery
            {
                Data = "service:1",
                Message = new Message { Chat = new Chat { Id = 1001 } }
            }
        };

        Assert.False(handler.CanHandle(update));
    }

    [Fact]
    public async Task StartHint_RepliesWithCommandHint()
    {
        var notifications = new RecordingNotificationService();
        var handler = CreateHandler(notifications, new StubLocalizer("Чтобы начать работу, отправьте команду /start."));

        await handler.HandleAsync(CreateTextUpdate("привет"), CancellationToken.None);

        Assert.Equal(1001, notifications.LastChatId);
        Assert.Equal("Чтобы начать работу, отправьте команду /start.", notifications.LastText);
        Assert.Null(notifications.LastMarkup);
    }

    [Fact]
    public void BotHandlers_KeepContactHandlerFirstAndRegisterStartHint()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Telegram:BotToken"] = "123456:pandora-handler-priority-token"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddTelegramBot(configuration);
        services.AddBotHandlers<AssemblyMarker>();

        var handlers = services
            .Where(descriptor => descriptor.ServiceType == typeof(IBotHandler))
            .Select(descriptor => descriptor.ImplementationType)
            .ToList();

        Assert.Equal(typeof(ContactBotHandler), handlers[0]);
        Assert.Contains(typeof(ServiceCallbackBotHandler), handlers);
        Assert.Contains(typeof(StartHintBotHandler), handlers);
    }

    [Fact]
    public void StartCommand_IsClaimedByContactHandlerBeforeStartHint()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Telegram:BotToken"] = "123456:pandora-handler-priority-token"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddTelegramBot(configuration);
        services.AddBotHandlers<AssemblyMarker>();

        var handlers = services
            .Where(descriptor => descriptor.ServiceType == typeof(IBotHandler))
            .Select(descriptor => descriptor.ImplementationType)
            .ToList();

        var startUpdate = CreateTextUpdate("/start");

        var contactIndex = handlers.IndexOf(typeof(ContactBotHandler));
        var startHintIndex = handlers.IndexOf(typeof(StartHintBotHandler));

        Assert.True(contactIndex >= 0);
        Assert.True(startHintIndex > contactIndex);
        Assert.True(new ContactBotHandler(null!, null!, null!).CanHandle(startUpdate));
        Assert.True(new StartHintBotHandler(null!, null!).CanHandle(startUpdate));
    }

    [Fact]
    public void StartHint_Phrase_ExistsInResource()
    {
        var localizer = new CoreSolution.Shared.Infrastructure.Localization.Localizer(
            new CoreSolution.Shared.Infrastructure.Localization.LocalizationProvider(
                typeof(Pandora.Infrastructure.Secrets.ConfigSecretStore).Assembly),
            new CoreSolution.Shared.Infrastructure.Sessions.RequestContext());

        var phrase = localizer.GetPhrase(
            CoreSolution.Shared.Constants.LocalizationConstants.IdleStateName,
            Pandora.Domain.Constants.Localization.LocalizationKeysConstants.Idle.StartHint,
            Language.Ru);

        Assert.Equal("Чтобы начать работу, отправьте команду /start.", phrase);
    }

    private static StartHintBotHandler CreateHandler(
        ITelegramNotificationService notifications,
        ILocalizer localizer)
    {
        return new StartHintBotHandler(notifications, localizer);
    }

    private static Update CreateTextUpdate(string text)
    {
        return new Update
        {
            Id = 1,
            Message = new Message
            {
                Text = text,
                Chat = new Chat { Id = 1001 },
                From = new User { Id = 1001 }
            }
        };
    }

    private sealed class StubLocalizer(string phrase) : ILocalizer
    {
        public string GetPhrase(string state, string key)
        {
            return phrase;
        }

        public string GetPhrase(string state, string key, Language language)
        {
            return phrase;
        }
    }

    private sealed class RecordingNotificationService : ITelegramNotificationService
    {
        public long? LastChatId { get; private set; }

        public string? LastText { get; private set; }

        public ReplyMarkup? LastMarkup { get; private set; }

        public Task<Message> SendMessageAsync(
            long chatId,
            string text,
            ReplyMarkup? replyMarkup = null,
            CancellationToken cancellationToken = default,
            TelegramSendOptions? sendOptions = null)
        {
            LastChatId = chatId;
            LastText = text;
            LastMarkup = replyMarkup;

            return Task.FromResult(new Message());
        }

        public Task<Message> SendAlertAsync(
            long chatId,
            string text,
            ReplyMarkup? replyMarkup = null,
            CancellationToken cancellationToken = default)
        {
            return SendMessageAsync(chatId, text, replyMarkup, cancellationToken);
        }

        public Task<Message> EditMessageAsync(
            long chatId,
            int messageId,
            string text,
            InlineKeyboardMarkup? replyMarkup = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Message());
        }

        public Task DeleteMessageAsync(long chatId, int messageId, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
