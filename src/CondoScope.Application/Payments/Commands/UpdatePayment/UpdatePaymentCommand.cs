using CondoScope.Domain.Enums;
using FluentResults;
using MediatR;

namespace CondoScope.Application.Payments.Commands;

public record UpdatePaymentCommand(string PaymentId, DateOnly PaymentDate, string UnitId, decimal Amount, PaymentMethod PaymentMethod, string ReferenceNumber, string Notes, string? OwnerId = null) : IRequest<Result<PaymentDto>>;
