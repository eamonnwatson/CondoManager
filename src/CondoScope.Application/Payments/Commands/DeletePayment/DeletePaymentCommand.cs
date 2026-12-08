using FluentResults;
using MediatR;

namespace CondoScope.Application.Payments.Commands;

public record DeletePaymentCommand(string PaymentId) : IRequest<Result>;
