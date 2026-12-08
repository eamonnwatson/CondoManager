using System.ComponentModel.DataAnnotations;

namespace CondoScope.Web.Components.Dialogs.Models;

public class UnitFormModel
{
    public string? UnitId { get; set; }
    [Required] public string UnitNumber { get; set; } = default!;
    [Required] public string Address { get; set; } = default!;
}
