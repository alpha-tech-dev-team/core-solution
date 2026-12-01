using Atlas.Domain.Interfaces.Services;
using Atlas.TgBot.Constants;
using Telegram.Bot;

namespace Atlas.TgBot.Notifications;

public sealed class IncidentNotifier : IIncidentNotifier
{
    private readonly ITelegramBotClient _client;

    public IncidentNotifier(ITelegramBotClient client)
    {
        _client = client;
    }

    public async Task SendAsync(long chatId, string text, CancellationToken cancellationToken = default)
    {
        foreach (var chunk in Split(text))
        {
            if (string.IsNullOrWhiteSpace(chunk))
            {
                continue;
            }

            await _client.SendMessage(
                chatId: chatId,
                text: chunk,
                disableNotification: false,
                cancellationToken: cancellationToken);
        }
    }

    private static IEnumerable<string> Split(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }

        var index = 0;
        while (index < text.Length)
        {
            var length = Math.Min(TelegramNotificationConstants.MaxMessageLength, text.Length - index);
            if (index + length < text.Length)
            {
                var windowLastIndex = index + length - 1;
                var breakAt = text.LastIndexOf(TelegramNotificationConstants.PreferredLineBreak, windowLastIndex, length);
                if (breakAt > index)
                {
                    length = breakAt - index + 1;
                }
            }

            yield return text.Substring(index, length);
            index += length;
        }
    }
}
