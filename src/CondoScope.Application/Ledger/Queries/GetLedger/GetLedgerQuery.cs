using FluentResults;
using MediatR;

namespace CondoScope.Application.Ledger.Queries.GetLedger;

public record GetLedgerQuery(int? Year = null) : IRequest<Result<IEnumerable<LedgerDTO>>>;