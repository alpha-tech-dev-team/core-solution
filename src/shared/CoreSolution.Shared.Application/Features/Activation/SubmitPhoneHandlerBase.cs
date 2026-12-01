using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Application.Behaviors;
using CoreSolution.Shared.Application.Messages;
using CoreSolution.Shared.Constants;
using CoreSolution.Shared.Models;
using CoreSolution.Shared.Results;
using MediatR;

namespace CoreSolution.Shared.Application.Features.Activation;

public abstract class SubmitPhoneHandlerBase : IRequestHandler<SubmitPhoneMessage, Result<WorkflowResponse>>
{
    private readonly IPhoneConfirmationService _phoneConfirmationService;
    private readonly IMediator _mediator;
    private readonly ILocalizer _localizer;
    private readonly ISessionService _sessionService;
    private readonly IIdentityClient _identityClient;
    private readonly SessionBehaviorOptions _options;
    private readonly string _initialStep;

    protected SubmitPhoneHandlerBase(
        IPhoneConfirmationService phoneConfirmationService,
        IMediator mediator,
        ILocalizer localizer,
        ISessionService sessionService,
        IIdentityClient identityClient,
        SessionBehaviorOptions options,
        string initialStep)
    {
        _phoneConfirmationService = phoneConfirmationService;
        _mediator = mediator;
        _localizer = localizer;
        _sessionService = sessionService;
        _identityClient = identityClient;
        _options = options;
        _initialStep = initialStep;
    }

    protected abstract IRequest<Result<WorkflowResponse>> CreateNextMessage(SubmitPhoneMessage request);

    public virtual async Task<Result<WorkflowResponse>> Handle(SubmitPhoneMessage request, CancellationToken cancellationToken)
    {
        if (request.Phone is null)
        {
            return await HandleWithoutPhoneAsync(request, cancellationToken);
        }

        var confirmationError = await _phoneConfirmationService.ConfirmAsync(
            request.TelegramUserId,
            request.Phone,
            _initialStep,
            cancellationToken);

        if (confirmationError is not null)
        {
            return Result<WorkflowResponse>.Failure(confirmationError switch
            {
                ErrorCodes.UserBlocked => ErrorCodes.UserBlocked,
                ErrorCodes.ServiceTemporarilyUnavailable => ErrorCodes.ServiceTemporarilyUnavailable,
                ErrorCodes.IdentityConfigurationMismatch => ErrorCodes.ServiceTemporarilyUnavailable,
                _ => ErrorCodes.AccessNotConfirmed
            });
        }

        return await _mediator.Send(CreateNextMessage(request), cancellationToken);
    }

    private async Task<Result<WorkflowResponse>> HandleWithoutPhoneAsync(
        SubmitPhoneMessage request,
        CancellationToken cancellationToken)
    {
        var session = await _sessionService.GetSession(request.TelegramUserId, cancellationToken);

        if (session is null)
        {
            return CreateContactRequest();
        }

        var accessError = await _identityClient.CheckUser(
            request.TelegramUserId,
            _options.ServiceName,
            cancellationToken);

        if (accessError is null)
        {
            return await _mediator.Send(CreateNextMessage(request), cancellationToken);
        }

        return accessError switch
        {
            ErrorCodes.UserBlocked => Result<WorkflowResponse>.Failure(ErrorCodes.UserBlocked),
            ErrorCodes.ServiceTemporarilyUnavailable or ErrorCodes.IdentityConfigurationMismatch =>
                Result<WorkflowResponse>.Failure(ErrorCodes.ServiceTemporarilyUnavailable),
            _ => CreateContactRequest()
        };
    }

    private Result<WorkflowResponse> CreateContactRequest()
    {
        return Result<WorkflowResponse>.Success(new WorkflowResponse
        {
            Text = _localizer.GetPhrase(LocalizationConstants.IdleStateName, LocalizationConstants.Idle.PhoneRequest),
            RequestContact = true,
            ContactButtonText = _localizer.GetPhrase(LocalizationConstants.IdleStateName, LocalizationConstants.Idle.BtnShareContact)
        });
    }
}
