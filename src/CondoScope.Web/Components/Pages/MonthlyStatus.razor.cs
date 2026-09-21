using CondoScope.Application.MonthlyStatus;
using CondoScope.Application.MonthlyStatus.Queries.GetMonthlyStatus;
using CondoScope.Web.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace CondoScope.Web.Components.Pages;

public partial class MonthlyStatus
{
    private static readonly string[] MonthNames = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    [Inject] private IMediator Mediator { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;

    private List<OwnerMonthlyStatusDto> ownerStatuses = [];

    protected override async Task OnInitializedAsync()
    {
        var statusResult = await Mediator.Send(new GetMonthlyStatusQuery());
        if (statusResult.ShowErrorsIfFailed(Snackbar))
            return;

        ownerStatuses = statusResult.Value.OrderBy(o => o.UnitNumber).ToList();
    }

    private static string GetStatusCssClass(MonthlyPaymentStatus? status) => status switch
    {
        MonthlyPaymentStatus.Paid => "status-square status-paid",
        MonthlyPaymentStatus.Late => "status-square status-late",
        MonthlyPaymentStatus.NotPaid => "status-square status-not-paid",
        _ => "status-square status-none"
    };

    private static string GetStatusTitle(MonthlyPaymentStatus? status) => status switch
    {
        MonthlyPaymentStatus.Paid => "Paid",
        MonthlyPaymentStatus.Late => "Late",
        MonthlyPaymentStatus.NotPaid => "Not Paid",
        _ => "No charge due"
    };
}
