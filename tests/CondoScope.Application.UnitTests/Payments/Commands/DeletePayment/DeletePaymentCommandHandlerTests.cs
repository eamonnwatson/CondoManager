using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Payments.Commands;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.Payments.Commands.DeletePayment;

[TestClass]
public class DeletePaymentCommandHandlerTests
{
    private readonly Mock<IPaymentRepository> paymentRepositoryMock = new(MockBehavior.Strict);

    [TestMethod]
    public async Task Handle_WhenPaymentFound_ReturnsSuccess()
    {
        var unit = Unit.Create("101", "Address", true, "System").Value;
        var payment = Payment.Create(new DateOnly(2025, 1, 1), unit, 100m, PaymentMethod.Cash, null, null, "System").Value;
        paymentRepositoryMock.Setup(r => r.GetByIdAsync(payment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(payment));
        paymentRepositoryMock.Setup(r => r.DeleteAsync(payment, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok());

        var handler = new DeletePaymentCommandHandler(paymentRepositoryMock.Object);
        var result = await handler.Handle(new DeletePaymentCommand(payment.Id.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        paymentRepositoryMock.Verify(r => r.DeleteAsync(payment, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Handle_WhenPaymentNotFound_ReturnsFailure()
    {
        var paymentId = Ulid.NewUlid();
        paymentRepositoryMock.Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Fail<Payment>("Payment not found."));

        var handler = new DeletePaymentCommandHandler(paymentRepositoryMock.Object);
        var result = await handler.Handle(new DeletePaymentCommand(paymentId.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        paymentRepositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Payment>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
