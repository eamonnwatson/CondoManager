using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.Payments.Commands;

internal class UpdatePaymentCommandHandler(IPaymentRepository paymentRepository, IUnitsRepository unitsRepository, IMapper mapper) : IRequestHandler<UpdatePaymentCommand, Result<PaymentDto>>
{
    public async Task<Result<PaymentDto>> Handle(UpdatePaymentCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.PaymentId, out var paymentId))
            return Result.Fail<PaymentDto>("Invalid Payment Id.");
        if (!Ulid.TryParse(request.UnitId, out var unitId))
            return Result.Fail<PaymentDto>("Invalid Unit Id.");

        var paymentResult = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
        if (paymentResult.IsFailed)
            return Result.Fail<PaymentDto>(paymentResult.Errors);

        var unitsResult = await unitsRepository.GetAllWithCurrentOwnerAsync(cancellationToken);
        if (unitsResult.IsFailed)
            return Result.Fail<PaymentDto>(unitsResult.Errors);

        var unit = unitsResult.Value.SingleOrDefault(u => u.Id == unitId);
        if (unit is null)
            return Result.Fail<PaymentDto>("Unit not found.");

        var payment = paymentResult.Value;
        payment.UpdateDetails(request.PaymentDate, unit, request.Amount, request.PaymentMethod,
            request.ReferenceNumber, request.Notes, "System");
        payment.AssignToOwner(Ulid.TryParse(request.OwnerId ?? string.Empty, out var ownerId) ? ownerId : null);

        return await paymentRepository.UpdateAsync(payment, cancellationToken)
            .Map(mapper.Map<PaymentDto>);
    }
}
