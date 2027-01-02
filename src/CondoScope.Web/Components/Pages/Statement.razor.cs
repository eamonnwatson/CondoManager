using CondoScope.Application.Units.Queries.GetUnitAccounts;
using CondoScope.Application.Common.Mapping;
using CondoScope.Application.Ledger;
using CondoScope.Application.Statement;
using CondoScope.Application.Statement.Queries;
using CondoScope.Application.Units;
using CondoScope.Application.Units.Queries.GetUnits;
using CondoScope.Application.Years.Queries.GetActivityYears;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace CondoScope.Web.Components.Pages;

public partial class Statement
{
    [Inject] public IMediator Mediator { get; set; } = default!;
    [Inject] public ISnackbar Snackbar { get; set; } = default!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;
    [Inject] private IMapper Mapper { get; set; } = default!;


    private List<UnitDto> units = [];
    private string selectedUnit = string.Empty;

    private StatementDto? statement;
    private List<UnitAccountDto> owners = [];
    private string? pickedOwner;

    private IReadOnlyList<int> years = [];
    private int selectedYear = DateTime.Today.Year;

    private DateTime AsOfDate =>
        selectedYear == DateTime.Today.Year ? DateTime.Today : new DateTime(selectedYear, 12, 31);

    protected override async Task OnInitializedAsync()
    {
        var unitResult = await Mediator.Send(new GetUnitsQuery());
        if (unitResult.ShowErrorsIfFailed(Snackbar))
            return;

        units = unitResult.Value.ToList();

        var yearsResult = await Mediator.Send(new GetActivityYearsQuery());
        if (!yearsResult.ShowErrorsIfFailed(Snackbar))
            years = yearsResult.Value;
    }

    private async Task OnYearChanged(int year)
    {
        selectedYear = year;
        if (!string.IsNullOrEmpty(selectedUnit))
            await OnUnitChanged();
    }

    private async Task OnUnitChanged()
    {
        var statementResult = await Mediator.Send(new GetStatementQuery(selectedUnit, selectedYear, pickedOwner));
        if (statementResult.ShowErrorsIfFailed(Snackbar))
        {
            // Never leave another unit or year on screen.
            statement = null;
            return;
        }

        statement = statementResult.Value;

    }

    private async Task OnUnitSelected()
    {
        pickedOwner = null;
        owners = [];
        var accounts = await Mediator.Send(new GetUnitAccountsQuery());
        if (!accounts.ShowErrorsIfFailed(Snackbar))
            owners = accounts.Value.Where(a => a.UnitId == selectedUnit).ToList();

        await OnUnitChanged();
    }

    private async Task OnOwnerChanged(string? ownerId)
    {
        pickedOwner = ownerId;
        await OnUnitChanged();
    }

    private async Task PrintStatement()
    {
        if (statement is null)
            return;

        var url = $"/statement-pdf/{selectedUnit}?year={selectedYear}";
        if (statement.OwnerId is not null)
            url += $"&owner={statement.OwnerId}";
        var pdfUrl = NavigationManager.ToAbsoluteUri(url).ToString();

        await JsRuntime.InvokeVoidAsync("open", pdfUrl, "_blank");
    }

    private string GetAccountStatus(AccountStatus? status)
    {
        if (status is null)
            return string.Empty;

        return Mapper.Map<string>(status);
    }
    
    private static Color GetColor(AccountStatus? status)
    {
        if (status is null)
            return Color.Default;

        return status switch
        {
            AccountStatus.Credit => Color.Info,
            AccountStatus.PaidInFull => Color.Success,
            AccountStatus.Outstanding => Color.Error,
            _ => Color.Default
        };

    }

}
