using CoreSolution.Shared.Models;
using CoreSolution.Shared.Results;
using MediatR;

namespace Pandora.TgBot.Application.Features.StartHint;

public record ShowStartHintMessage(long TelegramUserId, int MessageId) : IRequest<Result<WorkflowResponse>>;
