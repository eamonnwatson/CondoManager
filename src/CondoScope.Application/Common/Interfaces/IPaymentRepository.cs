using CondoScope.Domain.Entities;
using FluentResults;

namespace CondoScope.Application.Common.Interfaces;

public interface IPaymentRepository
{
    Task<Result<Payment>> AddAsync(Payment payment, CancellationToken token);
    Task<Result<IReadOnlyList<Payment>>> GetAllAsync(CancellationToken cancellationToken);
    Task<Result<Payment>> GetByIdAsync(Ulid paymentId, CancellationToken cancellationToken);
    Task<Result<Payment>> UpdateAsync(Payment payment, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(Payment payment, CancellationToken cancellationToken);
}
