using CondoScope.Application.Common.Interfaces;
using FluentResults;
using MediatR;

namespace CondoScope.Application.Payments.Commands;

internal class DeletePaymentCommandHandler(IPaymentRepository paymentRepository) : IRequestHandler<DeletePaymentCommand, Result>
{
    public async Task<Result> Handle(DeletePaymentCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.PaymentId, out var paymentId))
            return Result.Fail("Invalid Payment Id.");

        var paymentResult = await paymentRepository.GetByIdAsync(paymentId, cancellationToken);
        if (paymentResult.IsFailed)
            return Result.Fail(paymentResult.Errors);

        return await paymentRepository.DeleteAsync(paymentResult.Value, cancellationToken);
    }
}
