using CoreSolution.Shared.Abstractions;
using CoreSolution.Shared.Models;
using CoreSolution.Shared.Results;
using MediatR;
using Pandora.Domain.Constants.Localization;
using Pandora.Domain.Enums;

namespace Pandora.TgBot.Application.Features.StartHint;

public sealed class ShowStartHintHandler : IRequestHandler<ShowStartHintMessage, Result<WorkflowResponse>>
{
    private readonly ILocalizer _localizer;

    public ShowStartHintHandler(ILocalizer localizer)
    {
        _localizer = localizer;
    }

    public Task<Result<WorkflowResponse>> Handle(ShowStartHintMessage request, CancellationToken cancellationToken)
    {
        return Task.FromResult(Result<WorkflowResponse>.Success(new WorkflowResponse
        {
            Text = _localizer.GetPhrase(nameof(WorkflowStep.Idle), LocalizationKeysConstants.Idle.StartHint)
        }));
    }
}
