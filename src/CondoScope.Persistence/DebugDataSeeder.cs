using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using CondoScope.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace CondoScope.Persistence;

internal static class DebugDataSeeder
{
#if DEBUG
    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Units.AnyAsync(cancellationToken))
        {
            return;
        }

        const string createdBy = "debug-seed";

        var units = Enumerable.Range(1, 10)
            .Select(index => Unit.Create($"UNIT-{index:000}", $"{100 + index} Main Street", true, createdBy).Value)
            .ToList();

        var owners = Enumerable.Range(1, 10)
            .Select(index => Owner.Create(
                $"Owner {index}",
                Email.Create($"owner{index}@condoscope.local").Value,
                PhoneNumber.Create($"+1555000{index:000}").Value,
                createdBy).Value)
            .ToList();

        var ownershipStartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-1));

        for (var index = 0; index < units.Count; index++)
        {
            var assignResult = units[index].AssignOwner(owners[index], ownershipStartDate.AddMonths(index), createdBy);
            if (assignResult.IsFailed)
            {
                throw new InvalidOperationException($"Failed to assign owner for seed unit {units[index].UnitNumber}.");
            }
        }

        var payments = new List<Payment>();
        var random = new Random(42); // Seed for reproducibility
        var currentYear = DateTime.UtcNow.Year;
        var currentMonth = DateTime.UtcNow.Month;

        for (var unitIndex = 0; unitIndex < units.Count; unitIndex++)
        {
            var unit = units[unitIndex];

            // Add random payments for various months of current year
            for (var monthOffset = 0; monthOffset < 8; monthOffset++)
            {
                // Randomly skip some months for variety
                if (random.Next(0, 3) == 0) continue;

                var paymentMonth = currentMonth - monthOffset;
                var paymentYear = currentYear;
                if (paymentMonth <= 0)
                {
                    paymentMonth += 12;
                    paymentYear--;
                }

                var daysInMonth = DateTime.DaysInMonth(paymentYear, paymentMonth);
                var paymentDay = random.Next(1, daysInMonth + 1);
                var paymentDate = new DateOnly(paymentYear, paymentMonth, paymentDay);

                var paymentAmount = 350m + unitIndex * 10 + random.Next(50, 200);
                var paymentMethods = new[] { PaymentMethod.ETransfer, PaymentMethod.Cheque, PaymentMethod.Cash };
                var selectedMethod = paymentMethods[random.Next(paymentMethods.Length)];

                var paymentResult = Payment.Create(
                    paymentDate,
                    unit,
                    paymentAmount,
                    selectedMethod,
                    $"PMT-{unitIndex + 1:00}-{paymentDate:yyyy-MM-dd}",
                    "Debug seed payment",
                    createdBy);

                if (paymentResult.IsFailed)
                {
                    throw new InvalidOperationException($"Failed to create payment for seed unit {unit.UnitNumber}.");
                }

                payments.Add(paymentResult.Value);
            }
        }

        var feeCharges = new List<FeeCharge>();

        // Add monthly condo fees for every month of this year
        for (var month = 1; month <= 12; month++)
        {
            var chargeDate = new DateOnly(currentYear, month, 15);

            var condoFee = FeeCharge.Create(
                400m,
                chargeDate,
                $"Monthly condo contribution - {chargeDate:MMMM yyyy}",
                ChargeCategory.CondoFee,
                ChargeScope.AllUnits,
                null,
                createdBy,
                units);

            if (condoFee.IsFailed)
            {
                throw new InvalidOperationException("Failed to create monthly condo fee seed data.");
            }

            feeCharges.Add(condoFee.Value);

            // Add random reserve fees for most months
            if (random.Next(0, 3) != 0)
            {
                var reserveAmount = 100m + random.Next(50, 150);
                var reserveFee = FeeCharge.Create(
                    reserveAmount,
                    chargeDate.AddDays(5),
                    $"Reserve fund contribution - {chargeDate:MMMM yyyy}",
                    ChargeCategory.ReserveFee,
                    ChargeScope.AllUnits,
                    null,
                    createdBy,
                    units);

                if (reserveFee.IsFailed)
                {
                    throw new InvalidOperationException("Failed to create monthly reserve fee seed data.");
                }

                feeCharges.Add(reserveFee.Value);
            }

            // Add random other fees for specific units per month
            for (var unitIndex = 0; unitIndex < units.Count; unitIndex++)
            {
                if (random.Next(0, 2) == 0)
                {
                    var unit = units[unitIndex];
                    var otherFeeAmount = random.Next(50, 200);

                    var otherFee = FeeCharge.Create(
                        otherFeeAmount,
                        chargeDate.AddDays(3),
                        $"Special assessment - {chargeDate:MMMM yyyy}",
                        ChargeCategory.OtherFee,
                        ChargeScope.SpecificUnit,
                        unit,
                        createdBy);

                    if (otherFee.IsFailed)
                    {
                        throw new InvalidOperationException($"Failed to create monthly other fee for {unit.UnitNumber}.");
                    }

                    feeCharges.Add(otherFee.Value);
                }
            }
        }

        await dbContext.AddRangeAsync(units, cancellationToken);
        await dbContext.AddRangeAsync(owners, cancellationToken);
        await dbContext.AddRangeAsync(payments, cancellationToken);
        await dbContext.AddRangeAsync(feeCharges, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
#else
    public static Task SeedAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
#endif
}
