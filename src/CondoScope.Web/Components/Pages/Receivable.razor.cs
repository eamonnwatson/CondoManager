using CondoScope.Application.Common.Mapping;
using CondoScope.Application.Ledger;
using CondoScope.Application.Ledger.Queries.GetLedger;
using CondoScope.Application.Years.Queries.GetActivityYears;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace CondoScope.Web.Components.Pages;

public partial class Receivable
{
    private List<LedgerDTO> ledger = [];

    [Inject] public IMediator Mediator { get; set; } = default!; 
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private IMapper Mapper { get; set; } = default!;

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

        ledger = ledgerResult.Value.OrderBy(l => l.UnitNumber).ToList() ?? [];
        return true;
    }

    private string GetAccountStatus(AccountStatus status) =>
        Mapper.Map<string>(status);

}
