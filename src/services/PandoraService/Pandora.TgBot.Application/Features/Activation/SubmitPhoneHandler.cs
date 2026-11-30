using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Application.Features.Activation;
using CoreSolution.Shared.Application.Messages;
using CoreSolution.Shared.Constants;
using CoreSolution.Shared.Models;
using CoreSolution.Shared.Results;
using MediatR;
using Pandora.Domain.Constants;
using Pandora.Domain.Enums;
using Pandora.TgBot.Application.Common.Services;
using Pandora.TgBot.Application.Features.Services;

namespace Pandora.TgBot.Application.Features.Activation;

public sealed class SubmitPhoneHandler : SubmitPhoneHandlerBase
{
    private readonly IIdentityClient _identityClient;
    private readonly ISessionService _sessionService;
    private readonly ISessionFactory _sessionFactory;
    private readonly IMediator _mediator;
    private readonly ILocalizer _localizer;
    private readonly UserActivityAuditLogger _auditLogger;

    public SubmitPhoneHandler(
        IPhoneConfirmationService phoneConfirmationService,
        IMediator mediator,
        ILocalizer localizer,
        UserActivityAuditLogger auditLogger,
        IIdentityClient identityClient,
        ISessionService sessionService,
        ISessionFactory sessionFactory)
        : base(phoneConfirmationService, mediator, localizer, nameof(WorkflowStep.ServiceSelection))
    {
        _mediator = mediator;
        _localizer = localizer;
        _auditLogger = auditLogger;
        _identityClient = identityClient;
        _sessionService = sessionService;
        _sessionFactory = sessionFactory;
    }

    public override async Task<Result<WorkflowResponse>> Handle(SubmitPhoneMessage request, CancellationToken cancellationToken)
    {
        if (request.Phone is null)
        {
            return await HandleWithKnownAccessAsync(request, cancellationToken);
        }

        var result = await base.Handle(request, cancellationToken);

        if (result.IsSuccess)
        {
            await _auditLogger.Log(request.TelegramUserId, AuditConstants.Actions.SubmitPhone, targetItemId: null, cancellationToken);
        }

        return result;
    }

    private async Task<Result<WorkflowResponse>> HandleWithKnownAccessAsync(
        SubmitPhoneMessage request,
        CancellationToken cancellationToken)
    {
        var accessError = await _identityClient.CheckUser(
            request.TelegramUserId,
            PandoraConstants.ServiceName,
            cancellationToken);

        if (accessError == ErrorCodes.UserBlocked)
        {
            return Result<WorkflowResponse>.Failure(ErrorCodes.UserBlocked);
        }

        if (accessError is ErrorCodes.ServiceTemporarilyUnavailable or ErrorCodes.IdentityConfigurationMismatch)
        {
            return Result<WorkflowResponse>.Failure(ErrorCodes.ServiceTemporarilyUnavailable);
        }

        if (accessError is not null)
        {
            return Result<WorkflowResponse>.Success(new WorkflowResponse
            {
                Text = _localizer.GetPhrase(LocalizationConstants.IdleStateName, LocalizationConstants.Idle.PhoneRequest),
                RequestContact = true,
                ContactButtonText = _localizer.GetPhrase(LocalizationConstants.IdleStateName, LocalizationConstants.Idle.BtnShareContact)
            });
        }

        await _sessionService.SaveSession(
            _sessionFactory.Create(request.TelegramUserId, nameof(WorkflowStep.ServiceSelection)),
            cancellationToken);

        return await _mediator.Send(
            new ShowServicesMessage(request.TelegramUserId, request.MessageId),
            cancellationToken);
    }

    protected override IRequest<Result<WorkflowResponse>> CreateNextMessage(SubmitPhoneMessage request)
    {
        return new ShowServicesMessage(request.TelegramUserId, request.MessageId);
    }
}
