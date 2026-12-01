using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Application.Messages;
using CoreSolution.Shared.Constants;
using CoreSolution.Shared.Models;
using CoreSolution.Shared.Results;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CoreSolution.Shared.Application.Behaviors;

public sealed class SessionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    private readonly IRequestContext _requestContext;
    private readonly ISessionService _sessionService;
    private readonly ISessionFactory _sessionFactory;
    private readonly IIdentityClient _identityClient;
    private readonly IMediator _mediator;
    private readonly SessionBehaviorOptions _options;
    private readonly ILogger<SessionBehavior<TRequest, TResponse>> _logger;

    public SessionBehavior(
        IRequestContext requestContext,
        ISessionService sessionService,
        ISessionFactory sessionFactory,
        IIdentityClient identityClient,
        IMediator mediator,
        SessionBehaviorOptions options,
        ILogger<SessionBehavior<TRequest, TResponse>> logger)
    {
        _requestContext = requestContext;
        _sessionService = sessionService;
        _sessionFactory = sessionFactory;
        _identityClient = identityClient;
        _mediator = mediator;
        _options = options;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is not IAuthorizedBotRequest botRequest)
        {
            return await next(cancellationToken);
        }

        var session = _requestContext.Session
            ?? await _sessionService.GetSession(botRequest.TelegramUserId, cancellationToken);

        if (session is null)
        {
            var creation = await CreateSessionAsync(botRequest, cancellationToken);

            if (creation.Failure is not null)
            {
                return creation.Failure;
            }

            session = creation.Session!;
        }
        else if (IsAccessRecheckDue(session))
        {
            var failure = await RecheckAccessAsync(botRequest, session, cancellationToken);

            if (failure is not null)
            {
                return failure;
            }
        }

        _requestContext.Session = session;

        return await next(cancellationToken);
    }

    private bool IsAccessRecheckDue(UserSession session)
    {
        return _options.AccessRecheckInterval != Timeout.InfiniteTimeSpan
            && DateTime.UtcNow - session.AccessCheckedAt >= _options.AccessRecheckInterval;
    }

    private async Task<TResponse?> RecheckAccessAsync(
        IAuthorizedBotRequest botRequest,
        UserSession session,
        CancellationToken cancellationToken)
    {
        var accessError = await _identityClient.CheckUser(botRequest.TelegramUserId, _options.ServiceName, cancellationToken);

        if (accessError is null)
        {
            session.AccessCheckedAt = DateTime.UtcNow;
            await _sessionService.SaveSession(session, cancellationToken);

            return null;
        }

        if (accessError == ErrorCodes.ServiceTemporarilyUnavailable)
        {
            _logger.LogWarning("Identity временно недоступен при перепроверке доступа, пользователь {TgUserId}, сообщение {MessageId}", botRequest.TelegramUserId, botRequest.MessageId);

            return ResultFactory.Failure<TResponse>(ErrorCodes.SessionTemporarilyUnavailable);
        }

        if (accessError == ErrorCodes.IdentityConfigurationMismatch)
        {
            _logger.LogWarning("Identity отклонил внутренний API-ключ при перепроверке доступа, пользователь {TgUserId}, сообщение {MessageId}", botRequest.TelegramUserId, botRequest.MessageId);

            return ResultFactory.Failure<TResponse>(ErrorCodes.ServiceTemporarilyUnavailable);
        }

        await _sessionService.DeleteSession(botRequest.TelegramUserId, cancellationToken);

        _logger.LogWarning("Доступ отозван, сессия удалена, пользователь {TgUserId}, код {ErrorCode}, сообщение {MessageId}", botRequest.TelegramUserId, accessError, botRequest.MessageId);

        var failureCode = accessError == ErrorCodes.UserBlocked
            ? ErrorCodes.UserBlocked
            : ErrorCodes.AccessNotConfirmed;

        return ResultFactory.Failure<TResponse>(failureCode);
    }

    private async Task<(UserSession? Session, TResponse? Failure)> CreateSessionAsync(
        IAuthorizedBotRequest botRequest,
        CancellationToken cancellationToken)
    {
        var accessError = await _identityClient.CheckUser(botRequest.TelegramUserId, _options.ServiceName, cancellationToken);

        if (accessError == ErrorCodes.UserBlocked)
        {
            _logger.LogWarning("Доступ запрещен, пользователь {TgUserId} заблокирован, сообщение {MessageId}", botRequest.TelegramUserId, botRequest.MessageId);

            return (null, ResultFactory.Failure<TResponse>(ErrorCodes.UserBlocked));
        }

        if (accessError == ErrorCodes.ServiceTemporarilyUnavailable)
        {
            _logger.LogWarning("Identity временно недоступен, пользователь {TgUserId}, сообщение {MessageId}", botRequest.TelegramUserId, botRequest.MessageId);

            return (null, ResultFactory.Failure<TResponse>(ErrorCodes.SessionTemporarilyUnavailable));
        }

        if (accessError is not null)
        {
            _logger.LogWarning("Identity не подтвердил доступ, запрошен номер телефона, пользователь {TgUserId}, сообщение {MessageId}", botRequest.TelegramUserId, botRequest.MessageId);

            var activation = await _mediator.Send(
                new SubmitPhoneMessage(botRequest.TelegramUserId, botRequest.MessageId),
                cancellationToken);

            if (!activation.IsSuccess)
            {
                var errorCode = activation.ErrorCode;
                if (errorCode == ErrorCodes.IdentityConfigurationMismatch)
                {
                    errorCode = ErrorCodes.ServiceTemporarilyUnavailable;
                }

                return (null, ResultFactory.Failure<TResponse>(errorCode ?? ErrorCodes.AccessNotConfirmed));
            }

            return (null, ResultFactory.Success<TResponse, WorkflowResponse>(activation.Value!));
        }

        var session = _sessionFactory.Create(botRequest.TelegramUserId, _options.InitialStep);
        session.AccessCheckedAt = DateTime.UtcNow;
        await _sessionService.SaveSession(session, cancellationToken);

        _logger.LogInformation("Сессия восстановлена по identity, пользователь {TgUserId}, сообщение {MessageId}", botRequest.TelegramUserId, botRequest.MessageId);

        return (session, null);
    }
}
