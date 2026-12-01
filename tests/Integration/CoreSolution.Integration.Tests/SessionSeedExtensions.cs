using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Models;

namespace CoreSolution.Integration.Tests;

internal static class SessionSeedExtensions
{
    public static Task SaveAccessCheckedSession(this ISessionService sessionService, UserSession session, CancellationToken cancellationToken)
    {
        session.AccessCheckedAt = DateTime.UtcNow;
        return sessionService.SaveSession(session, cancellationToken);
    }
}
