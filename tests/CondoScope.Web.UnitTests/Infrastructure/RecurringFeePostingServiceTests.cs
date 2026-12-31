using CondoScope.Application.RecurringFees.Commands;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CondoScope.Web.UnitTests.Infrastructure;

[TestClass]
public class RecurringFeePostingServiceTests
{
    [TestMethod]
    public async Task PostDueAsync_WhenPostingThrows_DoesNotTakeTheAppDown()
    {
        var mediatorMock = new Mock<IMediator>(MockBehavior.Strict);
        mediatorMock
            .Setup(m => m.Send(It.IsAny<PostDueRecurringFeesCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        using var provider = new ServiceCollection().AddSingleton(mediatorMock.Object).BuildServiceProvider();
        using var service = new RecurringFeePostingService(
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<RecurringFeePostingService>.Instance);

        await service.PostDueAsync(CancellationToken.None);

        mediatorMock.VerifyAll();
    }
}
