using CondoScope.Application.Units.Queries.GetUnitAccounts;
using CondoScope.Application.Owners.Commands.CreateOwner;
using CondoScope.Application.Payments;
using CondoScope.Application.Payments.Commands;
using CondoScope.Application.Payments.Commands.CreatePayment;
using CondoScope.Application.Payments.Queries.GetPayments;
using CondoScope.Application.Units.Queries.GetUnits;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using CondoScope.Web.Components.Dialogs;
using CondoScope.Web.Components.Dialogs.Models;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace CondoScope.Web.Components.Pages;

public partial class Payments
{
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private IMediator Mediator { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;


    private List<PaymentDto> payments = default!;

    override protected async Task OnInitializedAsync()
    {
        var paymentResult = await Mediator.Send(new GetPaymentsQuery());
        if (paymentResult.ShowErrorsIfFailed(Snackbar))
            return;

        payments = paymentResult.Value.ToList();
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

        var accounts = await Mediator.Send(new GetUnitAccountsQuery());
        if (accounts.ShowErrorsIfFailed(Snackbar))
            return;

        var parameters = new DialogParameters<AddPaymentDialog>()
        {
            { nameof(AddPaymentDialog.Units), units.Value.ToList() },
            { nameof(AddPaymentDialog.Accounts), accounts.Value }
        };

        var dialog = await DialogService.ShowAsync<AddPaymentDialog>(parameters, options);
        var result = await dialog.Result;

        if (result is null || result.Canceled)
            return;

        if (result.Data is not AddPaymentFormModel newPayment)
            return;

        var addResult = await Mediator.Send(
            new CreatePaymentCommand(
                PaymentDate: DateOnly.FromDateTime(newPayment.PaymentDate ?? DateTime.Today),
                UnitId: newPayment.UnitId ?? string.Empty,
                Amount: newPayment.Amount ?? 0,
                PaymentMethod: (PaymentMethod)(newPayment.PaymentMethod ?? 0),
                ReferenceNumber: newPayment.Reference,
                Notes: newPayment.Notes, OwnerId: newPayment.OwnerId));

        if (addResult.ShowErrorsIfFailed(Snackbar))
            return;

        payments.Add(addResult.Value);

    }

    private async Task OpenEditDialog(PaymentDto payment)
    {
        var units = await Mediator.Send(new GetUnitsQuery());
        if (units.ShowErrorsIfFailed(Snackbar))
            return;

        var accounts = await Mediator.Send(new GetUnitAccountsQuery());
        if (accounts.ShowErrorsIfFailed(Snackbar))
            return;

        var parameters = new DialogParameters<AddPaymentDialog>()
        {
            { nameof(AddPaymentDialog.IsEditMode), true },
            { nameof(AddPaymentDialog.Model), new AddPaymentFormModel
                {
                    PaymentDate = payment.PaymentDate.ToDateTime(TimeOnly.MinValue),
                    UnitId = payment.Unit.UnitId,
                    Amount = payment.Amount,
                    PaymentMethod = (int)payment.PaymentMethod,
                    Reference = payment.Reference,
                    Notes = payment.Notes,
                    OwnerId = payment.OwnerId
                } },
            { nameof(AddPaymentDialog.Units), units.Value.ToList() },
            { nameof(AddPaymentDialog.Accounts), accounts.Value }
        };

        var dialog = await DialogService.ShowAsync<AddPaymentDialog>(parameters, new DialogOptions { FullWidth = true, MaxWidth = MaxWidth.Small });
        var result = await dialog.Result;
        if (result is null || result.Canceled || result.Data is not AddPaymentFormModel editedPayment)
            return;

        var updateResult = await Mediator.Send(new UpdatePaymentCommand(
            payment.Id,
            DateOnly.FromDateTime(editedPayment.PaymentDate ?? DateTime.Today),
            editedPayment.UnitId ?? string.Empty,
            editedPayment.Amount ?? 0,
            (PaymentMethod)(editedPayment.PaymentMethod ?? 0),
            editedPayment.Reference ?? string.Empty,
            editedPayment.Notes ?? string.Empty, editedPayment.OwnerId));
        if (updateResult.ShowErrorsIfFailed(Snackbar))
            return;

        var index = payments.FindIndex(p => p.Id == payment.Id);
        if (index >= 0)
            payments[index] = updateResult.Value;
    }

    private async Task DeletePayment(PaymentDto payment)
    {
        var confirmed = await DialogService.ShowMessageBoxAsync("Confirm Delete", $"Are you sure you want to delete this payment for unit {payment.Unit.UnitNumber}?", yesText: "Delete", cancelText: "Cancel");
        if (confirmed != true)
            return;

        var deleteResult = await Mediator.Send(new DeletePaymentCommand(payment.Id));
        if (deleteResult.ShowErrorsIfFailed(Snackbar))
            return;

        payments.RemoveAll(p => p.Id == payment.Id);
    }

}
