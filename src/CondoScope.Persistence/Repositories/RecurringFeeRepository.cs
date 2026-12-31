using CondoScope.Application.Common.Interfaces;
using CondoScope.Domain.Entities;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace CondoScope.Persistence.Repositories;

/// <remarks>
/// A Blazor page keeps one DbContext for as long as the tab is open, while the posting service writes from another.
/// Reads reload each fee so PostedThrough is never out of date.
/// </remarks>
internal class RecurringFeeRepository(AppDbContext dbContext) : BaseRepository, IRecurringFeeRepository
{
    public Task<Result> AddAsync(RecurringFee recurringFee, CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            dbContext.Add(recurringFee);
            await SaveAsync(token);
        });

    public Task<Result<IReadOnlyList<RecurringFee>>> GetAllAsync(CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            var recurringFees = await dbContext.RecurringFees
                .Include(rf => rf.Unit)
                .OrderBy(rf => rf.Description)
                .ToListAsync(token);

            foreach (var recurringFee in recurringFees)
                await dbContext.Entry(recurringFee).ReloadAsync(token);

            return (IReadOnlyList<RecurringFee>)recurringFees;
        });

    public Task<Result<RecurringFee>> GetByIdAsync(Ulid recurringFeeId, CancellationToken token) =>
        GetDataAsync(async () =>
        {
            var recurringFee = await dbContext.RecurringFees.FirstOrDefaultAsync(rf => rf.Id == recurringFeeId, token);
            if (recurringFee is not null)
                await dbContext.Entry(recurringFee).ReloadAsync(token);

            return recurringFee;
        }, $"Recurring fee with ID {recurringFeeId} not found.");

    public Task<Result> UpdateAsync(RecurringFee recurringFee, DateOnly today, CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            if (recurringFee.EndDate is { } endDate)
                await RemoveChargesDueAfterAsync(recurringFee, endDate > today ? endDate : today, token);

            await SaveAsync(token);
        });

    public Task<Result> DeleteAsync(RecurringFee recurringFee, DateOnly today, CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            await RemoveChargesDueAfterAsync(recurringFee, today, token);
            dbContext.Remove(recurringFee);
            await SaveAsync(token);
        });

    public Task<Result> PostChargesAsync(IReadOnlyCollection<FeeCharge> charges, CancellationToken token) =>
        ExecuteAsync(async () =>
        {
            dbContext.FeeCharges.AddRange(charges);
            await SaveAsync(token);
        });

    private async Task RemoveChargesDueAfterAsync(RecurringFee recurringFee, DateOnly date, CancellationToken token) =>
        dbContext.RemoveRange(await dbContext.FeeCharges
            .Where(fc => fc.RecurringFeeId == recurringFee.Id && fc.DueDate > date)
            .ToListAsync(token));

    private async Task SaveAsync(CancellationToken token)
    {
        try
        {
            await dbContext.SaveChangesAsync(token);
        }
        catch
        {
            // Otherwise every later save from this tab would retry the rejected changes.
            dbContext.ChangeTracker.Clear();
            throw;
        }
    }
}
