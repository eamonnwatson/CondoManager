using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Application.Payments;
using CondoScope.Application.Payments.Commands;
using CondoScope.Application.Units;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.Payments.Commands.UpdatePayment;

[TestClass]
public class UpdatePaymentCommandHandlerTests
{
    private readonly Mock<IPaymentRepository> paymentRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IUnitsRepository> unitsRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IMapper> mapperMock = new(MockBehavior.Strict);

    [TestMethod]
    public async Task Handle_WhenPaymentAndUnitFound_ReturnsUpdatedDto()
    {
        var unit = Unit.Create("101", "Address", true, "System").Value;
        var payment = Payment.Create(new DateOnly(2025, 1, 1), unit, 100m, PaymentMethod.Cash, "Old", null, "System").Value;
        var command = new UpdatePaymentCommand(payment.Id.ToString(), new DateOnly(2025, 2, 1), unit.Id.ToString(), 150m, PaymentMethod.Cheque, "New", "Updated");
        var unitDto = new UnitDto(unit.Id.ToString(), unit.UnitNumber, unit.Address, "", "");
        var expected = new PaymentDto(payment.Id.ToString(), unitDto, command.PaymentDate, command.Amount, command.PaymentMethod, command.ReferenceNumber, command.Notes);

        paymentRepositoryMock.Setup(r => r.GetByIdAsync(payment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(payment));
        unitsRepositoryMock.Setup(r => r.GetAllWithCurrentOwnerAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>([unit]));
        paymentRepositoryMock.Setup(r => r.UpdateAsync(payment, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(payment));
        mapperMock.Setup(m => m.Map<PaymentDto>(It.IsAny<object>())).Returns(expected);

        var handler = new UpdatePaymentCommandHandler(paymentRepositoryMock.Object, unitsRepositoryMock.Object, mapperMock.Object);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(150m, payment.Amount);
        Assert.AreEqual(PaymentMethod.Cheque, payment.Method);
        Assert.AreEqual("New", payment.Reference);
        Assert.AreEqual(expected, result.Value);
    }

    [TestMethod]
    public async Task Handle_WhenPaymentNotFound_ReturnsFailure()
    {
        var paymentId = Ulid.NewUlid();
        paymentRepositoryMock.Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Fail<Payment>("Payment not found."));

        var handler = new UpdatePaymentCommandHandler(paymentRepositoryMock.Object, unitsRepositoryMock.Object, mapperMock.Object);
        var result = await handler.Handle(new UpdatePaymentCommand(paymentId.ToString(), DateOnly.FromDateTime(DateTime.Today), Ulid.NewUlid().ToString(), 100m, PaymentMethod.Cash, "", ""), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        unitsRepositoryMock.Verify(r => r.GetAllWithCurrentOwnerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Handle_SetsAndClearsTheOwnerAssignment()
    {
        var unit = Unit.Create("101", "Address", true, "System").Value;
        var payment = Payment.Create(new DateOnly(2025, 1, 1), unit, 100m, PaymentMethod.Cash, null, null, "System").Value;
        var ownerId = Ulid.NewUlid();
        var command = new UpdatePaymentCommand(payment.Id.ToString(), new DateOnly(2025, 1, 1), unit.Id.ToString(), 100m, PaymentMethod.Cash, "", "", ownerId.ToString());
        paymentRepositoryMock.Setup(r => r.GetByIdAsync(payment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(payment));
        unitsRepositoryMock.Setup(r => r.GetAllWithCurrentOwnerAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>([unit]));
        paymentRepositoryMock.Setup(r => r.UpdateAsync(payment, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(payment));
        mapperMock.Setup(m => m.Map<PaymentDto>(It.IsAny<object>())).Returns((PaymentDto)null!);
        var handler = new UpdatePaymentCommandHandler(paymentRepositoryMock.Object, unitsRepositoryMock.Object, mapperMock.Object);

        await handler.Handle(command, CancellationToken.None);
        Assert.AreEqual(ownerId, payment.OwnerId);

        await handler.Handle(command with { OwnerId = null }, CancellationToken.None);
        Assert.IsNull(payment.OwnerId);
    }
}
