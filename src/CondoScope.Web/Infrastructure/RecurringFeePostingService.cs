using CondoScope.Application.RecurringFees.Commands;
using FluentResults;
using MediatR;

namespace CondoScope.Web.Infrastructure;

/// <summary>Posts recurring fees a week before they fall due. Also runs at startup, which catches up after downtime.</summary>
internal sealed class RecurringFeePostingService(IServiceScopeFactory scopeFactory, ILogger<RecurringFeePostingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            await PostDueAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task PostDueAsync(CancellationToken cancellationToken)
    {
        // An exception that escapes a BackgroundService stops the whole app. The next run tries again.
        try
        {
            using var scope = scopeFactory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var result = await mediator.Send(new PostDueRecurringFeesCommand(DateOnly.FromDateTime(DateTime.Today)), cancellationToken);

            if (result.IsFailed)
                logger.LogError(result.Errors.OfType<ExceptionalError>().FirstOrDefault()?.Exception, "Posting recurring fees failed: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Message)));
            else if (result.Value > 0)
                logger.LogInformation("Posted {Count} recurring fee charges.", result.Value);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Posting recurring fees failed.");
        }
    }
}
