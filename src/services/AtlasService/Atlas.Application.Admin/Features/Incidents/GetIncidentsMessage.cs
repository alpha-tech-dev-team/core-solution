using Atlas.Domain.Models;
using PagedMessage = CoreSolution.Shared.Models.PagedMessage;
using CoreSolution.Shared.Results;
using MediatR;

namespace Atlas.Application.Features.Incidents;

public sealed record GetIncidentsMessage : PagedMessage, IRequest<Result<PagedResult<IncidentPageItem>>>;
