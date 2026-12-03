using CoreSolution.Shared.TgBot.Abstractions;
using CoreSolution.Shared.TgBot.Extensions;
using MediatR;
using Pandora.TgBot.Application.Features.StartHint;
using Telegram.Bot.Types;

namespace Pandora.TgBot.BotHandlers;

public sealed class StartHintBotHandler : IBotHandler
{
    private readonly ITelegramNotificationService _telegramNotificationService;
    private readonly IMediator _mediator;
    private readonly IUserErrorMapper _userErrorMapper;

    public StartHintBotHandler(
        ITelegramNotificationService telegramNotificationService,
        IMediator mediator,
        IUserErrorMapper userErrorMapper)
    {
        _telegramNotificationService = telegramNotificationService;
        _mediator = mediator;
        _userErrorMapper = userErrorMapper;
    }

    public bool CanHandle(Update update)
    {
        return update.Message?.Text is not null;
    }

    public async Task HandleAsync(Update update, CancellationToken cancellationToken)
    {
        if (update.Message is not { Chat.Id: long tgUserId, MessageId: int messageId })
        {
            return;
        }

        var result = await _mediator.Send(new ShowStartHintMessage(tgUserId, messageId), cancellationToken);

        await _telegramNotificationService.SendMessageAsync(
            tgUserId,
            result.GetUserText(_userErrorMapper),
            result.ToTelegramMarkup(),
            cancellationToken);
    }
}
