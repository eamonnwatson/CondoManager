using FluentResults;
using MediatR;

namespace CondoScope.Application.Years.Queries.GetActivityYears;

/// <summary>Years that can be reported on, newest first. Always includes the current year.</summary>
public record GetActivityYearsQuery : IRequest<Result<IReadOnlyList<int>>>;
