using CondoScope.Application.Common.Mapping;
using CondoScope.Application.Ledger;
using CondoScope.Application.Ledger.Queries.GetLedger;
using CondoScope.Application.Years.Queries.GetActivityYears;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace CondoScope.Web.Components.Pages;

public partial class Dashboard
{
    [Inject] private IMediator Mediator { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private IMapper Mapper { get; set; } = default!;


    protected decimal[] ChartValues => [ledger.Sum(l => l.Payments), ledger.Where(l => l.Balance > 0).Sum(l => l.Balance)];
    protected string[] ChartLabels => ["Collected", "Outstanding"];

    private List<LedgerDTO> ledger = [];
    protected int ledgerCount;
    protected decimal totalCollected;
    protected decimal totalFees;
    protected decimal? collectionPercentage;

    private readonly PieChartOptions chartOptions = new() { ChartPalette = ["#4caf50", "#f44336"] };

    private IReadOnlyList<int> years = [];
    private int selectedYear = DateTime.Today.Year;

    protected override async Task OnInitializedAsync()
    {
        if (!await LoadLedger())
            return;

        var yearsResult = await Mediator.Send(new GetActivityYearsQuery());
        if (!yearsResult.ShowErrorsIfFailed(Snackbar))
            years = yearsResult.Value;
    }

    private async Task OnYearChanged(int year)
    {
        selectedYear = year;
        await LoadLedger();
    }

    private async Task<bool> LoadLedger()
    {
        var ledgerResult = await Mediator.Send(new GetLedgerQuery(selectedYear));
        if (ledgerResult.ShowErrorsIfFailed(Snackbar))
            return false;

        ledger = ledgerResult.Value.ToList() ?? [];
        ledgerCount = ledger.Count(l => l.IsActive && !l.IsOtherOwner);
        totalCollected = ledger.Sum(l => l.Payments);
        totalFees = ledger.Where(l => l.Balance > 0).Sum(l => l.Balance);
        collectionPercentage = CollectionRate(ledger);
        return true;
    }

    // Share of the amount due (carried debt plus this year's charges) that has been covered.
    // Capped per unit so one owner's prepayment cannot hide another's arrears.
    // Null when nothing is due, which the page shows as a dash rather than 0%.
    private static decimal? CollectionRate(IEnumerable<LedgerDTO> entries)
    {
        var due = 0m;
        var covered = 0m;
        foreach (var entry in entries)
        {
            var unitDue = entry.CondoFees + entry.ReserveFund + entry.OtherCharges + Math.Max(entry.PreviousBalance, 0);
            var available = entry.Payments + Math.Max(-entry.PreviousBalance, 0);
            due += unitDue;
            covered += Math.Min(available, unitDue);
        }

        return due > 0 ? covered / due : null;
    }

    private string GetAccountStatus(AccountStatus status) =>
        Mapper.Map<string>(status);

    private static Color GetColor(AccountStatus status)
    {
        return status switch
        {
            AccountStatus.PaidInFull => Color.Success,
            AccountStatus.Credit => Color.Info,
            AccountStatus.Outstanding => Color.Error,
            _ => Color.Default
        };
    }
}
