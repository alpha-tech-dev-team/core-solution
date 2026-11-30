using Atlas.Domain.Interfaces.Services;
using Telegram.Bot;

namespace Atlas.Infrastructure.Notifications;

public sealed class IncidentNotifier : IIncidentNotifier
{
    private const int MaxMessageLength = 4096;
    private readonly ITelegramBotClient _client;

    public IncidentNotifier(ITelegramBotClient client)
    {
        _client = client;
    }

    public async Task SendAsync(long chatId, string text, CancellationToken cancellationToken = default)
    {
        foreach (var chunk in Split(text))
        {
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
            yield return string.Empty;
            yield break;
        }

        var index = 0;
        while (index < text.Length)
        {
            var length = Math.Min(MaxMessageLength, text.Length - index);
            if (index + length < text.Length)
            {
                var breakAt = text.LastIndexOf('\n', index + length - 1, length);
                if (breakAt > index)
                    length = breakAt - index + 1;
            }

            yield return text.Substring(index, length);
            index += length;
        }
    }
}
