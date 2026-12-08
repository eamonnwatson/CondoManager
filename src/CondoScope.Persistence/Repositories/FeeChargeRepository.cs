using CondoScope.Application.Common.Interfaces;
using CondoScope.Domain.Entities;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace CondoScope.Persistence.Repositories;

internal class FeeChargeRepository(AppDbContext dbContext) : BaseRepository, IFeeChargeRepository
{
    public Task<Result<FeeCharge>> AddAsync(FeeCharge feeCharge, CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            await dbContext.AddAsync(feeCharge, token);
            await dbContext.SaveChangesAsync(token);
            return feeCharge;
        });

    public Task<Result<IReadOnlyList<FeeCharge>>> GetAllAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(async () => (IReadOnlyList<FeeCharge>)await dbContext.FeeCharges
            .Include(fc => fc.Units)
            .OrderByDescending(fc => fc.DueDate)
            .ToListAsync(cancellationToken));

    public Task<Result<FeeCharge>> GetByIdAsync(Ulid feeChargeId, CancellationToken cancellationToken) =>
        GetDataAsync(async () => await dbContext.FeeCharges
            .Include(fc => fc.Units)
            .FirstOrDefaultAsync(fc => fc.Id == feeChargeId, cancellationToken), $"Fee charge with ID {feeChargeId} not found.");

    public Task<Result<FeeCharge>> UpdateAsync(FeeCharge feeCharge, CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return feeCharge;
        });

    public Task<Result> DeleteAsync(FeeCharge feeCharge, CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            dbContext.Remove(feeCharge);
            await dbContext.SaveChangesAsync(cancellationToken);
        });

}
