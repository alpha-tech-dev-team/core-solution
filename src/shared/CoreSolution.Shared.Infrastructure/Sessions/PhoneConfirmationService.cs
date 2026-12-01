using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Constants;
using CoreSolution.Shared.Models;

namespace CoreSolution.Shared.Infrastructure.Sessions;

public sealed class PhoneConfirmationService : IPhoneConfirmationService
{
    private readonly IIdentityClient _identityClient;
    private readonly ISessionService _sessionService;
    private readonly ISessionFactory _sessionFactory;

    public PhoneConfirmationService(
        IIdentityClient identityClient,
        ISessionService sessionService,
        ISessionFactory sessionFactory)
    {
        _identityClient = identityClient;
        _sessionService = sessionService;
        _sessionFactory = sessionFactory;
    }

    public async Task<string?> ConfirmAsync(long telegramUserId, string? phone, string initialStep, CancellationToken cancellationToken)
    {
        var session = _sessionFactory.Create(telegramUserId, initialStep);

        if (phone is not null)
        {
            var error = await _identityClient.ActivateUser(telegramUserId, PhoneNumbers.Normalize(phone), cancellationToken);

            if (error is not null)
            {
                return error;
            }

            session.AccessCheckedAt = DateTime.UtcNow;
        }

        await _sessionService.SaveSession(session, cancellationToken);

        return null;
    }
}
