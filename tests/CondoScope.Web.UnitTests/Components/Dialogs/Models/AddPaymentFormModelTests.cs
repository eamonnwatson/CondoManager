using System.ComponentModel.DataAnnotations;
using CondoScope.Web.Components.Dialogs.Models;

namespace CondoScope.Web.UnitTests.Components.Dialogs.Models;

[TestClass]
public class AddPaymentFormModelTests
{
    [TestMethod]
    public void Validation_WithoutUnitOrMethod_SaysWhichIsMissing()
    {
        var model = new AddPaymentFormModel { PaymentDate = new DateTime(2027, 1, 1), Amount = 10m };
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        CollectionAssert.AreEquivalent(new[] { "Unit is required.", "Payment method is required." },
            results.Select(r => r.ErrorMessage).ToArray());
    }
}
