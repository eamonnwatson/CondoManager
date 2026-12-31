using CondoScope.Application.Common.Mapping;
using CondoScope.Application.FeeCharges;
using CondoScope.Application.FeeCharges.Commands;
using CondoScope.Application.FeeCharges.Commands.CreateFeeCharge;
using CondoScope.Application.FeeCharges.Queries.GetFeeCharges;
using CondoScope.Application.Owners.Commands.CreateOwner;
using CondoScope.Application.Units.Queries.GetUnits;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using CondoScope.Web.Components.Dialogs;
using CondoScope.Web.Components.Dialogs.Models;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using MudBlazor;

namespace CondoScope.Web.Components.Pages;

public partial class FeeCharges
{
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] internal IMediator Mediator { get; set; } = default!;
    [Inject] internal ISnackbar Snackbar { get; set; } = default!;
    [Inject] internal IMapper Mapper { get; set; } = default!;

    private List<FeeChargeDto> feeCharges = [];
    private bool isLoaded;

    protected override async Task OnInitializedAsync()
    {
        await LoadFeeCharges();
        isLoaded = true;
    }

    private async Task LoadFeeCharges()
    {
        var feeChargeResult = await Mediator.Send(new GetFeeChargesQuery());
        if (feeChargeResult.ShowErrorsIfFailed(Snackbar))
            return;

        feeCharges = feeChargeResult.Value.ToList();
    }

    private static string GetAppliesToString(FeeChargeDto feeCharge)
    {
        if (feeCharge.Scope == ChargeScope.AllUnits)
            return "All Units";

        return string.Join(", ", feeCharge.Units.Select(u => u.UnitNumber).Order());
    }

    private async Task OpenCreateDialog()
    {
        var options = new DialogOptions()
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Small
        };

        var units = await Mediator.Send(new GetUnitsQuery());
        if (units.ShowErrorsIfFailed(Snackbar))
            return;

        var parameters = new DialogParameters<AddFeeChargeDialog>()
        {
            { nameof(AddFeeChargeDialog.Units), units.Value.ToList() }
        };

        var dialog = await DialogService.ShowAsync<AddFeeChargeDialog>(parameters, options);
        var result = await dialog.Result;

        if (result is null || result.Canceled)
            return;

        if (result.Data is not AddFeeChargeFormModel newFeeCharge)
            return;

        var addResult = await Mediator.Send(
            new CreateFeeChargeCommand(
                DueDate: DateOnly.FromDateTime(newFeeCharge.DueDate ?? DateTime.Now),
                Description: newFeeCharge.Description,
                Amount: newFeeCharge.Amount,
                Category: (ChargeCategory)newFeeCharge.Category,
                Scope: (ChargeScope)newFeeCharge.Scope,
                UnitId: newFeeCharge.UnitId ?? string.Empty));

        if (addResult.ShowErrorsIfFailed(Snackbar))
            return;

        feeCharges.Add(addResult.Value);

    }

    private async Task OpenEditDialog(FeeChargeDto feeCharge)
    {
        var units = await Mediator.Send(new GetUnitsQuery());
        if (units.ShowErrorsIfFailed(Snackbar))
            return;

        var parameters = new DialogParameters<AddFeeChargeDialog>()
        {
            { nameof(AddFeeChargeDialog.IsEditMode), true },
            { nameof(AddFeeChargeDialog.Model), new AddFeeChargeFormModel
                {
                    DueDate = feeCharge.DueDate.ToDateTime(TimeOnly.MinValue),
                    Description = feeCharge.Description,
                    Amount = feeCharge.Amount,
                    Category = (int)feeCharge.Category,
                    Scope = (int)feeCharge.Scope,
                    UnitId = feeCharge.Scope == ChargeScope.SpecificUnit ? feeCharge.Units.FirstOrDefault()?.UnitId : null
                } },
            { nameof(AddFeeChargeDialog.Units), units.Value.ToList() }
        };

        var dialog = await DialogService.ShowAsync<AddFeeChargeDialog>(parameters, new DialogOptions { FullWidth = true, MaxWidth = MaxWidth.Small });
        var result = await dialog.Result;
        if (result is null || result.Canceled || result.Data is not AddFeeChargeFormModel editedFeeCharge)
            return;

        var updateResult = await Mediator.Send(new UpdateFeeChargeCommand(
            feeCharge.Id,
            DateOnly.FromDateTime(editedFeeCharge.DueDate ?? DateTime.Today),
            editedFeeCharge.Description,
            editedFeeCharge.Amount,
            (ChargeCategory)editedFeeCharge.Category,
            (ChargeScope)editedFeeCharge.Scope,
            editedFeeCharge.UnitId ?? string.Empty));
        if (updateResult.ShowErrorsIfFailed(Snackbar))
            return;

        var index = feeCharges.FindIndex(f => f.Id == feeCharge.Id);
        if (index >= 0)
            feeCharges[index] = updateResult.Value;
    }

    private async Task DeleteFeeCharge(FeeChargeDto feeCharge)
    {
        var note = feeCharge.RecurringFeeId is null ? string.Empty : " The recurring fee will not post it again.";
        var confirmed = await DialogService.ShowMessageBoxAsync("Confirm Delete", $"Are you sure you want to delete {feeCharge.Description}?{note}", yesText: "Delete", cancelText: "Cancel");
        if (confirmed != true)
            return;

        var deleteResult = await Mediator.Send(new DeleteFeeChargeCommand(feeCharge.Id));
        if (deleteResult.ShowErrorsIfFailed(Snackbar))
            return;

        feeCharges.RemoveAll(f => f.Id == feeCharge.Id);
    }

    private string GetCategory(ChargeCategory category) =>
        Mapper.Map<string>(category);

}
