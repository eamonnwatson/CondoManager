using CondoScope.Application.Owners.Commands.CreateOwner;
using CondoScope.Application.Payments.Queries.GetPayments;
using CondoScope.Application.Units.Queries.GetUnitAccounts;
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

    override protected Task OnInitializedAsync() => LoadUnits();

    private async Task LoadUnits()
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

    private async Task TransferOwnership(UnitDto unitDto)
    {
        var accounts = await Mediator.Send(new GetUnitAccountsQuery());
        if (accounts.ShowErrorsIfFailed(Snackbar))
            return;

        var seller = accounts.Value.Single(a => a.UnitId == unitDto.UnitId && a.To is null);
        var parameters = new DialogParameters<AddOwnerDialog>
        {
            { x => x.TransferOf, unitDto },
            { x => x.Seller, seller },
            { x => x.Model, new AddOwnerFormModel { UnitId = unitDto.UnitId } }
        };

        var dialog = await DialogService.ShowAsync<AddOwnerDialog>(parameters, new DialogOptions { FullWidth = true, MaxWidth = MaxWidth.Small });
        var result = await dialog.Result;
        if (result is null || result.Canceled || result.Data is not AddOwnerFormModel buyer)
            return;

        var closing = DateOnly.FromDateTime(buyer.EffectiveDate!.Value);
        var transfer = await Mediator.Send(new CreateOwnerCommand(buyer.Name, buyer.EmailAddress, buyer.PhoneNumber, unitDto.UnitId, closing));
        if (transfer.ShowErrorsIfFailed(Snackbar))
            return;

        await LoadUnits();
        Snackbar.Add($"Unit {unitDto.UnitNumber} now belongs to {buyer.Name}.", Severity.Success);
        await WarnAboutLaterPayments(unitDto, closing, seller.OwnerName, buyer.Name);
    }

    // Money already entered with a date from closing on now counts for the buyer. It may be the seller's post-dated cheque.
    private async Task WarnAboutLaterPayments(UnitDto unit, DateOnly closing, string seller, string buyer)
    {
        var payments = await Mediator.Send(new GetPaymentsQuery());
        if (payments.ShowErrorsIfFailed(Snackbar))
            return;

        var count = payments.Value.Count(p => p.Unit.UnitId == unit.UnitId && p.PaymentDate >= closing && p.OwnerId is null);
        if (count > 0)
            Snackbar.Add($"{count} payment(s) dated {closing:yyyy-MM-dd} or later now count for {buyer}. If {seller} paid any, edit them on the Payments page.",
                Severity.Warning, options => options.RequireInteraction = true);
    }
}
