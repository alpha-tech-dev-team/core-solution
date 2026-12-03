using CoreSolution.Shared.Enums;
using CoreSolution.Shared.Models;
using CoreSolution.Shared.Results;
using CoreSolution.Shared.TgBot.Abstractions;
using CoreSolution.Shared.TgBot.BotHandlers;
using CoreSolution.Shared.TgBot.DependencyInjection;
using MediatR;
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
    private const long TelegramUserId = 1001;

    [Fact]
    public void CanHandle_PlainTextMessage_ReturnsTrue()
    {
        var handler = CreateHandler(new RecordingNotificationService());

        Assert.True(handler.CanHandle(CreateTextUpdate("привет")));
    }

    [Fact]
    public void CanHandle_CallbackQuery_ReturnsFalse()
    {
        var handler = CreateHandler(new RecordingNotificationService());

        var update = new Update
        {
            CallbackQuery = new CallbackQuery
            {
                Data = "service:1",
                Message = new Message { Chat = new Chat { Id = TelegramUserId } }
            }
        };

        Assert.False(handler.CanHandle(update));
    }

    [Fact]
    public async Task Handle_TextMessage_SendsStartHint()
    {
        var notifications = new RecordingNotificationService();
        var handler = CreateHandler(notifications, Success("подсказка"));

        await handler.HandleAsync(CreateTextUpdate("привет"), CancellationToken.None);

        Assert.Equal(TelegramUserId, notifications.LastChatId);
        Assert.Equal("подсказка", notifications.LastText);
        Assert.Null(notifications.LastMarkup);
    }

    [Fact]
    public async Task Handle_FailedResult_SendsMappedError()
    {
        var notifications = new RecordingNotificationService();
        var mediator = new StubMediator(Result<WorkflowResponse>.Failure("UnexpectedError"));
        var handler = CreateHandler(notifications, mediator, new StubErrorMapper("текст ошибки"));

        await handler.HandleAsync(CreateTextUpdate("привет"), CancellationToken.None);

        Assert.Equal("текст ошибки", notifications.LastText);
    }

    [Fact]
    public void CanHandle_StartCommand_ContactHandlerMatchesFirst()
    {
        var handler = CreateHandler(new RecordingNotificationService());
        var startUpdate = CreateTextUpdate("/start");

        Assert.True(new ContactBotHandler(null!, null!, null!).CanHandle(startUpdate));
        Assert.True(handler.CanHandle(startUpdate));
    }

    [Fact]
    public void BotHandlers_ContactHandlerRegisteredFirst()
    {
        var services = new ServiceCollection();
        services.AddTelegramBot(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Telegram:BotToken"] = "123456:pandora-handler-priority-token"
                })
                .Build());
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
    public void StartHint_Phrase_ExistsInResource()
    {
        var localizer = new CoreSolution.Shared.Infrastructure.Localization.Localizer(
            new CoreSolution.Shared.Infrastructure.Localization.LocalizationProvider(
                typeof(Pandora.Infrastructure.Secrets.ConfigSecretStore).Assembly),
            new CoreSolution.Shared.Infrastructure.Sessions.RequestContext());

        var phrase = localizer.GetPhrase(
            nameof(Pandora.Domain.Enums.WorkflowStep.Idle),
            Pandora.Domain.Constants.Localization.LocalizationKeysConstants.Idle.StartHint,
            Language.Ru);

        Assert.Equal("Чтобы начать работу, отправьте команду /start.", phrase);
    }

    private static StartHintBotHandler CreateHandler(ITelegramNotificationService notifications)
    {
        return CreateHandler(notifications, Success("подсказка"));
    }

    private static StartHintBotHandler CreateHandler(
        ITelegramNotificationService notifications,
        Result<WorkflowResponse> response)
    {
        return CreateHandler(notifications, new StubMediator(response), new StubErrorMapper());
    }

    private static StartHintBotHandler CreateHandler(
        ITelegramNotificationService notifications,
        IMediator mediator,
        IUserErrorMapper errorMapper)
    {
        return new StartHintBotHandler(notifications, mediator, errorMapper);
    }

    private static Result<WorkflowResponse> Success(string text)
    {
        return Result<WorkflowResponse>.Success(new WorkflowResponse { Text = text });
    }

    private static Update CreateTextUpdate(string text)
    {
        return new Update
        {
            Id = 1,
            Message = new Message
            {
                Text = text,
                Chat = new Chat { Id = TelegramUserId },
                From = new User { Id = TelegramUserId }
            }
        };
    }

    private sealed class StubErrorMapper(string text = "") : IUserErrorMapper
    {
        public string Map(string errorCode)
        {
            return text;
        }
    }

    private sealed class StubMediator(Result<WorkflowResponse> response) : IMediator
    {
        public Task<TResponse> Send<TResponse>(
            IRequest<TResponse> request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult((TResponse)(object)response);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest
        {
            return Task.CompletedTask;
        }

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<object?>(response);
        }

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
            IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default)
        {
            return EmptyStream<TResponse>();
        }

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
        {
            return EmptyStream<object?>();
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            return Task.CompletedTask;
        }

        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        private static async IAsyncEnumerable<T> EmptyStream<T>()
        {
            await Task.CompletedTask;

            yield break;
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
