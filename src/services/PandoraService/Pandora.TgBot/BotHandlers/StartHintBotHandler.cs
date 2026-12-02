using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Constants;
using CoreSolution.Shared.TgBot.Abstractions;
using Pandora.Domain.Constants.Localization;
using Telegram.Bot.Types;

namespace Pandora.TgBot.BotHandlers;

public sealed class StartHintBotHandler : IBotHandler
{
    private readonly ITelegramNotificationService _telegramNotificationService;
    private readonly ILocalizer _localizer;

    public StartHintBotHandler(
        ITelegramNotificationService telegramNotificationService,
        ILocalizer localizer)
    {
        _telegramNotificationService = telegramNotificationService;
        _localizer = localizer;
    }

    public bool CanHandle(Update update)
    {
        return update.Message?.Text is not null;
    }

    public async Task HandleAsync(Update update, CancellationToken cancellationToken)
    {
        if (update.Message is not { Chat.Id: long telegramUserId })
        {
            return;
        }

        var text = _localizer.GetPhrase(LocalizationConstants.IdleStateName, LocalizationKeysConstants.Idle.StartHint);

        await _telegramNotificationService.SendMessageAsync(
            telegramUserId,
            text,
            cancellationToken: cancellationToken);
    }
}
