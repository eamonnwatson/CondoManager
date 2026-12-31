using CondoScope.Application.Common.Mapping;
using CondoScope.Application.FeeCharges;
using CondoScope.Application.RecurringFees;
using CondoScope.Application.RecurringFees.Commands;
using CondoScope.Application.RecurringFees.Queries;
using CondoScope.Application.Units.Queries.GetUnits;
using CondoScope.Domain.Enums;
using CondoScope.Web.Components.Dialogs;
using CondoScope.Web.Components.Dialogs.Models;
using CondoScope.Web.Infrastructure;
using FluentResults;
using MediatR;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace CondoScope.Web.Components;

public partial class RecurringFeesCard
{
    private static readonly DialogOptions Options = new() { FullWidth = true, MaxWidth = MaxWidth.Small };

    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private IMediator Mediator { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private IMapper Mapper { get; set; } = default!;

    [Parameter] public IReadOnlyList<FeeChargeDto> Charges { get; set; } = [];

    /// <summary>Raised after every save, because saving can post charges or take back ones not due yet.</summary>
    [Parameter] public EventCallback OnChargesChanged { get; set; }

    private List<RecurringFeeDto> recurringFees = [];

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    protected override Task OnInitializedAsync() => LoadRecurringFees();

    private async Task LoadRecurringFees()
    {
        var result = await Mediator.Send(new GetRecurringFeesQuery());
        if (result.ShowErrorsIfFailed(Snackbar))
            return;

        recurringFees = result.Value.OrderBy(f => f.IsEnded).ThenBy(f => f.Description).ToList();
    }

    private async Task OpenCreateDialog()
    {
        if (await ShowFeeDialog(null) is not { } model)
            return;

        await Save(new CreateRecurringFeeCommand(model.Description, model.Amount, model.Category, model.Frequency,
            DateOnly.FromDateTime(model.StartDate!.Value), ToDateOnly(model.EndDate), model.UnitId));
    }

    private async Task OpenEditDialog(RecurringFeeDto fee)
    {
        if (await ShowFeeDialog(fee) is not { } model)
            return;

        await Save(new UpdateRecurringFeeCommand(fee.Id, model.Description, model.Amount, model.Category, model.Frequency,
            DateOnly.FromDateTime(model.StartDate!.Value), ToDateOnly(model.EndDate), model.UnitId));
    }

    private async Task OpenEndDialog(RecurringFeeDto fee)
    {
        var parameters = new DialogParameters<EndRecurringFeeDialog>
        {
            { nameof(EndRecurringFeeDialog.Fee), fee },
            { nameof(EndRecurringFeeDialog.Charges), Charges }
        };
        var dialog = await DialogService.ShowAsync<EndRecurringFeeDialog>(parameters, Options);
        var result = await dialog.Result;
        if (result is null || result.Canceled || result.Data is not DateOnly lastDay)
            return;

        await Save(new UpdateRecurringFeeCommand(fee.Id, fee.Description, fee.Amount, fee.Category, fee.Frequency,
            fee.StartDate, lastDay, fee.UnitId));
    }

    private async Task DeleteRecurringFee(RecurringFeeDto fee)
    {
        var notice = fee.RemovalNotice(Today, Charges);
        var confirmed = await DialogService.ShowMessageBoxAsync("Delete Recurring Fee",
            $"Delete {fee.Description}? {notice} Charges already due stay on the accounts.", yesText: "Delete", cancelText: "Cancel");
        if (confirmed == true)
            await Save(new DeleteRecurringFeeCommand(fee.Id));
    }

    private async Task<RecurringFeeFormModel?> ShowFeeDialog(RecurringFeeDto? fee)
    {
        var units = await Mediator.Send(new GetUnitsQuery());
        if (units.ShowErrorsIfFailed(Snackbar))
            return null;

        var parameters = new DialogParameters<RecurringFeeDialog>
        {
            { nameof(RecurringFeeDialog.Fee), fee },
            { nameof(RecurringFeeDialog.Units), units.Value.Where(u => u.IsActive || u.UnitId == fee?.UnitId).ToList() },
            { nameof(RecurringFeeDialog.Charges), Charges }
        };
        var dialog = await DialogService.ShowAsync<RecurringFeeDialog>(parameters, Options);
        var result = await dialog.Result;
        return result is null || result.Canceled ? null : result.Data as RecurringFeeFormModel;
    }

    private async Task Save(IRequest<Result> command)
    {
        var saved = await Mediator.Send(command);
        if (saved.ShowErrorsIfFailed(Snackbar))
            return;

        // Do not make the user wait for the hourly run when a charge is already due.
        var posted = await Mediator.Send(new PostDueRecurringFeesCommand(Today));
        if (!posted.ShowErrorsIfFailed(Snackbar) && posted.Value > 0)
            Snackbar.Add(posted.Value == 1 ? "1 charge posted" : $"{posted.Value} charges posted", Severity.Success);

        await OnChargesChanged.InvokeAsync();
        await LoadRecurringFees();
    }

    private static DateOnly? ToDateOnly(DateTime? date) => date is { } value ? DateOnly.FromDateTime(value) : null;

    private static string RowClass(RecurringFeeDto fee, int index) => fee.IsEnded ? "ended-row" : string.Empty;

    private string GetCategory(ChargeCategory category) => Mapper.Map<string>(category);
}
