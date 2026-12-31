using CondoScope.Application.Common.Mapping;
using CondoScope.Domain.Entities;

namespace CondoScope.Application.RecurringFees;

internal class RecurringFeeMapper : IMapModule
{
    public void RegisterMaps(IMapper mapper)
    {
        mapper.Register<RecurringFee, RecurringFeeDto>(rf => new RecurringFeeDto(
            Id: rf.Id.ToString(),
            Description: rf.Description,
            Amount: rf.Amount,
            Category: rf.Category,
            Frequency: rf.Frequency,
            StartDate: rf.StartDate,
            EndDate: rf.EndDate,
            UnitId: rf.UnitId?.ToString(),
            UnitNumber: rf.Unit?.UnitNumber,
            NextChargeDate: rf.NextChargeDate,
            HasPosted: rf.HasPosted));
    }
}
