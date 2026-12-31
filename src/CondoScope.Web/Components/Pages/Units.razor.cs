using CondoScope.Application.Units;
using CondoScope.Application.Units.Commands;
using CondoScope.Application.Units.Queries.GetUnits;
using CondoScope.Web.Components.Dialogs;
using CondoScope.Web.Components.Dialogs.Models;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace CondoScope.Web.Components.Pages;

public partial class Units
{

    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private IMediator Mediator { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;


    private List<UnitDto> units = default!;

    override protected async Task OnInitializedAsync()
    {
        var unitResult = await Mediator.Send(new GetUnitsQuery());
        if (unitResult.ShowErrorsIfFailed(Snackbar))
            return;

        // Deleting a unit only deactivates it, so its past charges and payments stay on the reports.
        units = unitResult.Value.Where(u => u.IsActive).ToList();
    }

    private async Task OpenCreateDialog()
    {
        var options = new DialogOptions()
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Small
        };

        var parameters = new DialogParameters<UnitDialog>
        {
            { x => x.IsEditMode, false },
            { x => x.Model, new UnitFormModel() }
        };

        var dialog = await DialogService.ShowAsync<UnitDialog>(options: options, parameters: parameters);
        var result = await dialog.Result;

        if (result is null || result.Canceled)
            return;

        if (result.Data is not UnitFormModel newUnit)
            return;

        var addResult = await Mediator.Send(new CreateUnitCommand(newUnit.UnitNumber, newUnit.Address));
        if (addResult.ShowErrorsIfFailed(Snackbar))
            return;

        units.Add(addResult.Value);
    }

    private async Task OpenEditDialog(UnitDto unitDto)
    {
        var options = new DialogOptions()
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Small
        };

        var parameters = new DialogParameters<UnitDialog>
        {
            { x => x.IsEditMode, true },
            { x => x.Model, new UnitFormModel { UnitId = unitDto.UnitId, UnitNumber = unitDto.UnitNumber, Address = unitDto.Address } }
        };

        var dialog = await DialogService.ShowAsync<UnitDialog>(options: options, parameters: parameters);
        var result = await dialog.Result;

        if (result is null || result.Canceled)
            return;

        if (result.Data is not UnitFormModel editedUnit)
            return;

        var updateResult = await Mediator.Send(new UpdateUnitCommand(unitDto.UnitId, editedUnit.UnitNumber, editedUnit.Address));
        if (updateResult.ShowErrorsIfFailed(Snackbar))
            return;

        var index = units.FindIndex(u => u.UnitId == unitDto.UnitId);
        if (index >= 0)
            units[index] = updateResult.Value;
    }

    private async Task DeleteUnit(UnitDto unitDto)
    {
        var confirmed = await DialogService.ShowMessageBoxAsync(
            "Confirm Delete",
            $"Are you sure you want to delete unit {unitDto.UnitNumber}?",
            yesText: "Delete",
            cancelText: "Cancel");

        if (confirmed != true)
            return;

        var deleteResult = await Mediator.Send(new DeleteUnitCommand(unitDto.UnitId));
        if (deleteResult.ShowErrorsIfFailed(Snackbar))
            return;

        units.RemoveAll(u => u.UnitId == unitDto.UnitId);
    }
}
