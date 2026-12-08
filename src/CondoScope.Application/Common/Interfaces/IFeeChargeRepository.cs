using CondoScope.Domain.Entities;
using FluentResults;

namespace CondoScope.Application.Common.Interfaces;

public interface IFeeChargeRepository
{
    Task<Result<FeeCharge>> AddAsync(FeeCharge feeCharge, CancellationToken token);
    Task<Result<IReadOnlyList<FeeCharge>>> GetAllAsync(CancellationToken cancellationToken);
    Task<Result<FeeCharge>> GetByIdAsync(Ulid feeChargeId, CancellationToken cancellationToken);
    Task<Result<FeeCharge>> UpdateAsync(FeeCharge feeCharge, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(FeeCharge feeCharge, CancellationToken cancellationToken);
}
