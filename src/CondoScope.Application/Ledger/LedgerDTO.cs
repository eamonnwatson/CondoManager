namespace CondoScope.Application.Ledger;

public record LedgerDTO(string UnitNumber, string OwnerName, AccountStatus AccountStatus, decimal CondoFees, decimal ReserveFund, decimal OtherCharges, decimal Payments, decimal Balance, decimal PreviousBalance = 0m, bool IsActive = true, bool IsOtherOwner = false);
