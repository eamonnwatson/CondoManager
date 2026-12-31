using CondoScope.Domain.Entities;
using FluentResults;

namespace CondoScope.Application.Common.Interfaces;

public interface IRecurringFeeRepository
{
    Task<Result> AddAsync(RecurringFee recurringFee, CancellationToken token);
    Task<Result<IReadOnlyList<RecurringFee>>> GetAllAsync(CancellationToken token);
    Task<Result<RecurringFee>> GetByIdAsync(Ulid recurringFeeId, CancellationToken token);

    /// <summary>Saves the fee and removes charges it posted early that now fall after its end date.</summary>
    Task<Result> UpdateAsync(RecurringFee recurringFee, DateOnly today, CancellationToken token);

    /// <summary>Deletes the fee and the charges it posted early. Charges already due stay.</summary>
    Task<Result> DeleteAsync(RecurringFee recurringFee, DateOnly today, CancellationToken token);

    /// <summary>Saves the charges together with the recurring fees that posted them, all or nothing.</summary>
    Task<Result> PostChargesAsync(IReadOnlyCollection<FeeCharge> charges, CancellationToken token);
}
