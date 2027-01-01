using System.ComponentModel.DataAnnotations;

namespace CondoScope.Web.Components.Dialogs.Models;

public class AddPaymentFormModel
{
    [Required] public DateTime? PaymentDate { get; set; }
    [Required(ErrorMessage = "Unit is required.")] public string? UnitId { get; set; }
    [Required] public decimal? Amount { get; set; }
    [Required(ErrorMessage = "Payment method is required.")] public int? PaymentMethod { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public string? OwnerId { get; set; }
}
